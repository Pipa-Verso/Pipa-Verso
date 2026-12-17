# Biblioteca do gerador da Arena Reelo (roda dentro do Blender aberto, via tools/arena/bl.sh).
# Eixos: X = leste, Y = norte, Z = para cima. Entrada principal no sul (−Y). Unidades em metros.
# Medidas que o avatar toca seguem o mapa aprovado (02_correcoes_0310.blend): degrau piso 0,27 / espelho 0,1875,
# faixa mínima 0,90 m, corrimão 0,92 m acima do bico (tubo r 0,022, montantes a cada ≤0,9 m), guarda 1,05 m.
import bpy, bmesh, math, random
from mathutils import Vector, Matrix

PISO, ESP = 0.27, 0.1875
RUA_Z = 0.0          # asfalto
CALC_Z = 0.15        # calçada / praça
PLAT = CALC_Z + 16 * ESP   # 3.15 — tampo da plataforma da arena (16 degraus acima da praça)
CAMPO_A, CAMPO_B = 72.0, 56.0            # gramado oval
ANEL_A, ANEL_B = CAMPO_A + 10.0, CAMPO_B + 10.0   # borda externa do passeio em volta do campo (82, 66)
ARQ_IN_A, ARQ_IN_B = ANEL_A + 2.0, ANEL_B + 2.0  # início das arquibancadas (84, 68)
FILA_PROF, FILA_ALT = 0.81, 0.375        # fila de assentos: 3 pisos × 2 espelhos
CONC_LARG = 7.0                          # passeio externo atrás das arquibancadas
EXT_A, EXT_B = 116.0, 98.0               # borda da plataforma (fundo/lados)

# ---------------------------------------------------------------- materiais
_CORES = {
    "concreto": (0.80, 0.76, 0.68), "concreto_escuro": (0.62, 0.60, 0.55),
    "piso_bege": (0.86, 0.79, 0.63), "piso_laranja": (0.78, 0.38, 0.16), "piso_claro": (0.92, 0.88, 0.78),
    "grama": (0.46, 0.63, 0.20), "terra": (0.55, 0.42, 0.28),
    "asfalto": (0.23, 0.23, 0.25), "calcada": (0.74, 0.71, 0.64), "faixa_branca": (0.95, 0.95, 0.92), "faixa_amarela": (0.95, 0.80, 0.15),
    "assento_amarelo": (0.96, 0.76, 0.10), "assento_azul": (0.18, 0.45, 0.82), "assento_laranja": (0.95, 0.50, 0.14),
    "madeira": (0.72, 0.38, 0.14), "aco": (0.30, 0.32, 0.36), "ferro": (0.12, 0.13, 0.14), "grade_azul": (0.20, 0.55, 0.75),
    "mural_verde": (0.20, 0.70, 0.45), "mural_amarelo": (0.98, 0.80, 0.15), "mural_laranja": (0.96, 0.52, 0.15),
    "mural_azul": (0.22, 0.55, 0.85), "mural_claro": (0.90, 0.86, 0.75),
    "telha_laranja": (0.80, 0.36, 0.16), "telha_cinza": (0.36, 0.38, 0.42), "parede_amarela": (0.96, 0.74, 0.18), "parede_laranja": (0.93, 0.52, 0.18),
    "tronco": (0.48, 0.36, 0.24), "folha": (0.28, 0.58, 0.20), "folha_clara": (0.50, 0.75, 0.25),
    "vidro": (0.55, 0.70, 0.80), "vergalhao_pintado": (0.10, 0.11, 0.12), "porta": (0.40, 0.26, 0.14), "caixa": (0.76, 0.58, 0.32), "branco": (0.93, 0.93, 0.90),
}
MURAIS = ["mural_verde", "mural_amarelo", "mural_laranja", "mural_azul", "mural_claro"]


def mat(nome):
    m = bpy.data.materials.get(nome)
    if m is None:
        m = bpy.data.materials.new(nome)
        m.diffuse_color = (*_CORES.get(nome, (0.7, 0.7, 0.7)), 1.0)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf: bsdf.inputs["Base Color"].default_value = (*_CORES.get(nome, (0.7, 0.7, 0.7)), 1.0); bsdf.inputs["Roughness"].default_value = 0.8
    return m


def colecao(nome, pai=None):
    c = bpy.data.collections.get(nome)
    if c is None:
        c = bpy.data.collections.new(nome)
        (pai or bpy.context.scene.collection).children.link(c)
    return c


def empty(nome, loc, col, pai=None):
    e = bpy.data.objects.get(nome)
    if e is None:
        e = bpy.data.objects.new(nome, None); col.objects.link(e)
    e.empty_display_type = 'PLAIN_AXES'; e.empty_display_size = 2.0
    e.location = loc
    if pai is not None: pendurar(e, pai)
    bpy.context.view_layer.update()
    return e


def pendurar(ob, pai):
    """pendura mantendo a posição de mundo (regra: nunca ler matrix_world sem update antes)"""
    bpy.context.view_layer.update()
    ob.parent = pai
    ob.matrix_parent_inverse = pai.matrix_world.inverted()


def objeto(nome, bm, mats, col, pai=None, suave=False):
    """bm em coordenadas de mundo; mats = material ou lista (índices de material já atribuídos nas faces)"""
    me = bpy.data.meshes.new(nome)
    bm.normal_update(); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    if not isinstance(mats, (list, tuple)): mats = [mats]
    for m in mats: me.materials.append(m)
    if suave:
        for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(nome, me); col.objects.link(ob)
    if pai is not None: pendurar(ob, pai)
    return ob


def apagar(prefixos=(), colecoes=()):
    for o in list(bpy.data.objects):
        if any(o.name.startswith(p) for p in prefixos): bpy.data.objects.remove(o, do_unlink=True)
    for n in colecoes:
        c = bpy.data.collections.get(n)
        if c:
            for o in list(c.all_objects): bpy.data.objects.remove(o, do_unlink=True)
    for me in list(bpy.data.meshes):
        if me.users == 0: bpy.data.meshes.remove(me)


# ---------------------------------------------------------------- geometria básica
def elipse(a, b, g0, g1, n):
    """pontos (x, y) da elipse entre os ângulos g0..g1 (graus), n+1 pontos"""
    return [(a * math.cos(math.radians(g0 + (g1 - g0) * i / n)), b * math.sin(math.radians(g0 + (g1 - g0) * i / n))) for i in range(n + 1)]


def bm_caixa(bm, x0, x1, y0, y1, z0, z1, mi=0):
    vs = [bm.verts.new((x, y, z)) for z in (z0, z1) for (x, y) in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
    for q in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
        f = bm.faces.new([vs[i] for i in q]); f.material_index = mi
    return vs


def bm_caixa_girada(bm, cx, cy, ang, lx, ly, z0, z1, mi=0):
    """caixa centrada em (cx, cy), girada ang graus, lados lx × ly, alturas z0..z1"""
    c, s = math.cos(math.radians(ang)), math.sin(math.radians(ang))
    def P(a, b): return (cx + a * c - b * s, cy + a * s + b * c)
    cs = [P(-lx / 2, -ly / 2), P(lx / 2, -ly / 2), P(lx / 2, ly / 2), P(-lx / 2, ly / 2)]
    vs = [bm.verts.new((x, y, z)) for z in (z0, z1) for (x, y) in cs]
    for q in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
        f = bm.faces.new([vs[i] for i in q]); f.material_index = mi
    return vs


def bm_prisma(bm, poly, z0, z1, mi=0, mi_topo=None, mi_lado=None):
    """polígono (lista xy, sem repetir o 1º) extrudado de z0 a z1"""
    poly = anti_horario(poly)
    base = [bm.verts.new((x, y, z0)) for x, y in poly]
    topo = [bm.verts.new((x, y, z1)) for x, y in poly]
    f = bm.faces.new(list(reversed(base))); f.material_index = mi
    f = bm.faces.new(topo); f.material_index = mi if mi_topo is None else mi_topo
    n = len(poly)
    for i in range(n):
        f = bm.faces.new([base[i], base[(i + 1) % n], topo[(i + 1) % n], topo[i]]); f.material_index = mi if mi_lado is None else mi_lado
    return base, topo


def area2(poly):
    return sum(poly[i][0] * poly[(i + 1) % len(poly)][1] - poly[(i + 1) % len(poly)][0] * poly[i][1] for i in range(len(poly))) / 2


def anti_horario(poly):
    return list(poly) if area2(poly) > 0 else list(reversed(poly))


def bm_poligono(bm, poly, z, mi=0):
    f = bm.faces.new([bm.verts.new((x, y, z)) for x, y in anti_horario(poly)]); f.material_index = mi
    return f


def bm_faixa(bm, lado_a, lado_b, z, mi=0):
    """faixa (quad strip) entre duas polilinhas com o mesmo nº de pontos, plana em z"""
    va = [bm.verts.new((x, y, z)) for x, y in lado_a]
    vb = [bm.verts.new((x, y, z)) for x, y in lado_b]
    for i in range(len(va) - 1):
        f = bm.faces.new([va[i], va[i + 1], vb[i + 1], vb[i]]); f.material_index = mi
        # 02/12/2026 item 04: tampo SEMPRE para cima. Com o contorno anti-horário e o lado b por fora, este quad saía virado
        # para baixo (Bairro_Arena/Rua_asfalto 100 % virado; material de dupla face acende "por baixo" = mancha azul-acinzentada).
        f.normal_update()
        if f.normal.z < 0: f.normal_flip()


def bm_faixa_solida(bm, lado_a, lado_b, z0, z1, mi=0, fechar=False):
    """sólido entre duas polilinhas (mesmo nº de pontos), de z0 a z1"""
    n = len(lado_a)
    A0 = [bm.verts.new((x, y, z0)) for x, y in lado_a]; B0 = [bm.verts.new((x, y, z0)) for x, y in lado_b]
    A1 = [bm.verts.new((x, y, z1)) for x, y in lado_a]; B1 = [bm.verts.new((x, y, z1)) for x, y in lado_b]
    rng = range(n) if fechar else range(n - 1)
    for i in rng:
        j = (i + 1) % n
        for q in ((A1[i], A1[j], B1[j], B1[i]), (B0[i], B0[j], A0[j], A0[i]), (A0[i], A0[j], A1[j], A1[i]), (B1[i], B1[j], B0[j], B0[i])):
            f = bm.faces.new(q); f.material_index = mi
    if not fechar:
        for q in ((A0[0], A1[0], B1[0], B0[0]), (B0[-1], B1[-1], A1[-1], A0[-1])):
            f = bm.faces.new(q); f.material_index = mi


def bm_tubo(bm, pontos, r, lados=6, mi=0):
    """tubo poligonal ao longo de uma polilinha 3D"""
    pts = [Vector(p) for p in pontos]
    aneis = []
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        u = d.cross(Vector((0, 0, 1)))
        if u.length < 1e-4: u = d.cross(Vector((1, 0, 0)))
        u.normalize(); v = d.cross(u).normalized()
        aneis.append([bm.verts.new(p + (u * math.cos(2 * math.pi * k / lados) + v * math.sin(2 * math.pi * k / lados)) * r) for k in range(lados)])
    for i in range(len(aneis) - 1):
        for k in range(lados):
            f = bm.faces.new([aneis[i][k], aneis[i][(k + 1) % lados], aneis[i + 1][(k + 1) % lados], aneis[i + 1][k]]); f.material_index = mi
    for anel, inv in ((aneis[0], True), (aneis[-1], False)):
        f = bm.faces.new(list(reversed(anel)) if inv else anel); f.material_index = mi


def bm_cilindro(bm, cx, cy, z0, z1, r0, r1=None, lados=8, mi=0):
    r1 = r0 if r1 is None else r1
    b = [bm.verts.new((cx + r0 * math.cos(2 * math.pi * k / lados), cy + r0 * math.sin(2 * math.pi * k / lados), z0)) for k in range(lados)]
    t = [bm.verts.new((cx + r1 * math.cos(2 * math.pi * k / lados), cy + r1 * math.sin(2 * math.pi * k / lados), z1)) for k in range(lados)]
    for k in range(lados):
        f = bm.faces.new([b[k], b[(k + 1) % lados], t[(k + 1) % lados], t[k]]); f.material_index = mi
    f = bm.faces.new(list(reversed(b))); f.material_index = mi
    f = bm.faces.new(t); f.material_index = mi


# ---------------------------------------------------------------- polígono convexo: casco e deslocamento
def casco(pts):
    pts = sorted(set((round(x, 4), round(y, 4)) for x, y in pts))
    def cross(o, a, b): return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
    lo, up = [], []
    for p in pts:
        while len(lo) >= 2 and cross(lo[-2], lo[-1], p) <= 0: lo.pop()
        lo.append(p)
    for p in reversed(pts):
        while len(up) >= 2 and cross(up[-2], up[-1], p) <= 0: up.pop()
        up.append(p)
    return lo[:-1] + up[:-1]       # anti-horário


def deslocar(poly, d):
    """desloca um polígono convexo anti-horário para fora em d (interseção das arestas deslocadas)"""
    n = len(poly); linhas = []
    for i in range(n):
        p, q = Vector(poly[i]), Vector(poly[(i + 1) % n])
        t = (q - p).normalized(); nrm = Vector((t.y, -t.x))
        linhas.append((p + nrm * d, t))
    out = []
    for i in range(n):
        (p1, t1), (p2, t2) = linhas[i - 1], linhas[i]
        den = t1.x * t2.y - t1.y * t2.x
        if abs(den) < 1e-9: out.append((p2.x, p2.y)); continue
        s = ((p2.x - p1.x) * t2.y - (p2.y - p1.y) * t2.x) / den
        r = p1 + t1 * s; out.append((r.x, r.y))
    return out


def reamostrar(poly, passo):
    """reamostra um polígono fechado a cada ~passo m (mantém os vértices originais)"""
    out = []
    n = len(poly)
    for i in range(n):
        p, q = Vector(poly[i]), Vector(poly[(i + 1) % n])
        L = (q - p).length; k = max(1, int(L / passo))
        for j in range(k): r = p + (q - p) * (j / k); out.append((r.x, r.y))
    return out


# ---------------------------------------------------------------- escadas, guardas, pérgolas, murais, palmeiras
def escada(nome, col, pe, direcao, largura, z0, z1, pai=None, muretas=True, guarda_lados=(), mat_nome="concreto", degrau_entrada=True):
    """lance reto: pé (x, y) no nível z0, sobe na direção (dx, dy) até z1. Degraus 0,27 × 0,1875 (LEI).
    Sobra de altura (< 1 espelho) vira degrau de entrada no pé. muretas: paredes laterais de 0,25 m.
    guarda_lados: tuplas em ('esq','dir') com corrimão de ferro 0,92 m acima do bico."""
    H = z1 - z0
    n = int(H / ESP + 1e-6); sobra = H - n * ESP
    d = Vector(direcao).normalized(); f = Vector((-d.y, d.x))   # f = esquerda de quem sobe
    P = Vector(pe)
    degraus = []        # (s0, s1, zbase, ztopo)
    s = 0.0; z = z0
    if sobra > 0.01 and degrau_entrada:
        degraus.append((s, s + PISO, z, z + sobra)); s += PISO; z += sobra
    for i in range(n):
        degraus.append((s, s + PISO, z, z + ESP)); s += PISO; z += ESP
    comp = s
    bm = bmesh.new(); m_al = mat(mat_nome)
    # perfil escalonado (s, z) extrudado na largura; maciço até z0 − 0,05
    perfil = [(0.0, z0 - 0.05)]
    for s0, s1, zb, zt in degraus: perfil += [(s0, zt), (s1, zt)]
    perfil.append((comp, z0 - 0.05))
    lados = []
    for sinal in (-1, 1):
        lados.append([bm.verts.new((*(P + d * ss + f * (sinal * largura / 2)), zz)) for ss, zz in perfil])
    bm.faces.new(lados[0]); bm.faces.new(list(reversed(lados[1])))
    for i in range(len(perfil) - 1):
        bm.faces.new([lados[0][i], lados[1][i], lados[1][i + 1], lados[0][i + 1]])
    bm.faces.new([lados[1][0], lados[0][0], lados[0][-1], lados[1][-1]])
    if muretas:
        for sinal in (-1, 1):
            c = P + f * (sinal * (largura / 2 + 0.125))
            # mureta: prisma inclinado acompanhando os bicos, topo 0,9 m acima
            top0 = degraus[0][3] + 0.9; top1 = degraus[-1][3] + 0.9
            a = c - f * 0.125 * 0 ;
            pts = [(c + f * (-0.125)), (c + f * 0.125)]
            q = []
            for lado in pts:
                q.append([bm.verts.new((*(lado), z0 - 0.05)), bm.verts.new((*(lado), top0)), bm.verts.new((*(lado + d * comp), top1)), bm.verts.new((*(lado + d * comp), z0 - 0.05))])
            bm.faces.new(q[0]); bm.faces.new(list(reversed(q[1])))
            for i in range(4):
                bm.faces.new([q[0][i], q[1][i], q[1][(i + 1) % 4], q[0][(i + 1) % 4]])
    ob = objeto(nome, bm, m_al, col, pai)
    for lado in guarda_lados:
        sinal = 1 if lado == "esq" else -1
        c = P + f * (sinal * (largura / 2 - 0.08))
        pts = [(*(c + d * 0.0), degraus[0][3] + 0.92), (*(c + d * comp), degraus[-1][3] + 0.92)]
        guarda(nome + "_corrimao_" + lado, col, pts, pai, altura=None, pontos_z=True)
    ob["degraus"] = len(degraus); ob["comprimento"] = round(comp, 3); ob["largura"] = largura
    return ob, comp


def guarda(nome, col, pontos, pai=None, altura=1.05, pontos_z=False, passo=0.9, r_tubo=0.022, fechado=False):
    """guarda-corpo de ferro: pontos 2D (altura fixa sobre z do primeiro ponto dado como (x, y, z)) ou pontos 3D
    já na altura do corrimão (pontos_z=True). Montantes a cada ≤ passo, corrimão + barra intermediária."""
    bm = bmesh.new()
    if pontos_z:
        topo = [Vector(p) for p in pontos]
    else:
        topo = [Vector((p[0], p[1], p[2] + altura)) for p in pontos]
    if fechado: topo.append(topo[0])
    bm_tubo(bm, topo, r_tubo)
    meio = [Vector((p.x, p.y, p.z - 0.45)) for p in topo]
    bm_tubo(bm, meio, 0.014)
    for i in range(len(topo) - 1):
        p, q = topo[i], topo[i + 1]; L = (q - p).length; k = max(1, math.ceil(L / passo))
        for j in range(k + (1 if i == len(topo) - 2 else 0)):
            c = p + (q - p) * (j / k)
            bm_cilindro(bm, c.x, c.y, c.z - (altura if altura else 0.92) - 0.02, c.z, 0.028, lados=6)
    return objeto(nome, bm, mat("ferro"), col, pai)


def mural(nome, col, p0, p1, z0, z1, pai=None, esp=0.06, semente=0):
    """painel de mural com triângulos coloridos (triângulos do mural de Reelo) entre p0 e p1 (xy), alturas z0..z1.
    Fica na face voltada para a esquerda de p0→p1."""
    rnd = random.Random(semente)
    d = (Vector(p1) - Vector(p0)); L = d.length; d.normalize(); nrm = Vector((-d.y, d.x))
    bm = bmesh.new()
    nx = max(1, round(L / 1.6)); nz = max(1, round((z1 - z0) / 1.6))
    mats = [mat(m) for m in MURAIS]
    P0 = Vector(p0)
    for i in range(nx):
        for j in range(nz):
            x0, x1 = L * i / nx, L * (i + 1) / nx; za, zb = z0 + (z1 - z0) * j / nz, z0 + (z1 - z0) * (j + 1) / nz
            a = P0 + d * x0; b = P0 + d * x1
            v = [bm.verts.new((a.x, a.y, za)), bm.verts.new((b.x, b.y, za)), bm.verts.new((b.x, b.y, zb)), bm.verts.new((a.x, a.y, zb))]
            if rnd.random() < 0.5:
                tris = [(0, 1, 2), (0, 2, 3)]
            else:
                tris = [(0, 1, 3), (1, 2, 3)]
            for t in tris:
                f = bm.faces.new([v[k] for k in t]); f.material_index = rnd.randrange(len(mats))
    # espessura: desloca para fora pela normal
    bmesh.ops.translate(bm, verts=bm.verts, vec=(nrm.x * esp, nrm.y * esp, 0))
    return objeto(nome, bm, mats, col, pai)


def pergola(nome, col, p0, p1, largura, z_base, pai=None, altura=4.5, passo_ripa=0.35):
    """pérgola de madeira sobre vigas de aço: de p0 a p1 (eixo), largura total, apoiada em pilares de aço a cada ~6 m"""
    d = (Vector(p1) - Vector(p0)); L = d.length; d.normalize(); f = Vector((-d.y, d.x))
    bm = bmesh.new(); m_mad, m_aco = mat("madeira"), mat("aco")
    P0 = Vector(p0); zt = z_base + altura
    # vigas longitudinais (2) de aço
    for sinal in (-1, 1):
        c = P0 + f * (sinal * (largura / 2 - 0.3))
        bm_caixa_girada(bm, *(c + d * (L / 2)), math.degrees(math.atan2(d.y, d.x)), L, 0.25, zt - 0.35, zt, 1)
    # ripas transversais
    n = int(L / passo_ripa)
    for i in range(n + 1):
        c = P0 + d * (L * i / n)
        bm_caixa_girada(bm, c.x, c.y, math.degrees(math.atan2(d.y, d.x)), 0.08, largura, zt, zt + 0.22, 0)
    # pilares
    k = max(1, round(L / 6.0))
    for i in range(k + 1):
        for sinal in (-1, 1):
            c = P0 + d * (L * i / k) + f * (sinal * (largura / 2 - 0.3))
            bm_caixa(bm, c.x - 0.14, c.x + 0.14, c.y - 0.14, c.y + 0.14, z_base, zt - 0.3, 1)
    return objeto(nome, bm, [m_mad, m_aco], col, pai)


_PALMA = {}


def palmeira(nome, col, x, y, z, altura=7.0, pai=None, semente=0):
    """palmeira cartoon: tronco cônico + 9 folhas (malha compartilhada por altura)"""
    chave = round(altura, 1)
    if chave not in _PALMA:
        bm = bmesh.new(); rnd = random.Random(1)
        bm_cilindro(bm, 0, 0, 0, altura, 0.28, 0.18, lados=8, mi=0)
        for k in range(9):
            ang = 2 * math.pi * k / 9 + rnd.uniform(-0.2, 0.2); c, s = math.cos(ang), math.sin(ang)
            pts = []
            for t in (0.0, 0.3, 0.6, 1.0):
                r = 3.2 * t; zz = altura + 0.6 * math.sin(math.pi * t * 0.9) - 1.6 * t * t
                pts.append((r * c, r * s, zz))
            w = [0.12, 0.42, 0.40, 0.08]
            esq = [bm.verts.new((px - s * ww, py + c * ww, pz)) for (px, py, pz), ww in zip(pts, w)]
            dir_ = [bm.verts.new((px + s * ww, py - c * ww, pz)) for (px, py, pz), ww in zip(pts, w)]
            for i in range(3):
                f = bm.faces.new([esq[i], dir_[i], dir_[i + 1], esq[i + 1]]); f.material_index = 1 + (k % 2)
        me = bpy.data.meshes.new(f"Palmeira_{chave}m")
        bm.normal_update(); bm.to_mesh(me); bm.free()
        for m in ("tronco", "folha", "folha_clara"): me.materials.append(mat(m))
        _PALMA[chave] = me
    ob = bpy.data.objects.new(nome, _PALMA[chave]); col.objects.link(ob)
    ob.location = (x, y, z); ob.rotation_euler = (0, 0, random.Random(semente).uniform(0, 6.28))
    if pai is not None: pendurar(ob, pai)
    return ob


def canteiro(nome, col, x0, x1, y0, y1, z, pai=None, alt=0.6, plantas=False, semente=0):
    """canteiro elevado de concreto com terra e arbustos cartoon"""
    bm = bmesh.new(); mats = [mat("concreto"), mat("terra"), mat("folha"), mat("folha_clara")]
    e = 0.15
    bm_caixa(bm, x0, x1, y0, y1, z, z + alt, 0)
    bm_caixa(bm, x0 + e, x1 - e, y0 + e, y1 - e, z + alt, z + alt + 0.02, 1)
    if plantas:
        rnd = random.Random(semente)
        n = max(1, int((x1 - x0) * (y1 - y0) / 2.5))
        for i in range(n):
            cx, cy = rnd.uniform(x0 + 0.5, x1 - 0.5), rnd.uniform(y0 + 0.5, y1 - 0.5)
            r = rnd.uniform(0.35, 0.7); h = rnd.uniform(0.5, 1.1)
            bm_cilindro(bm, cx, cy, z + alt, z + alt + h, r, r * 0.6, lados=7, mi=2 + (i % 2))
    return objeto(nome, bm, mats, col, pai)


def foto(caminho):
    """foto do viewport sem roubar foco"""
    w = bpy.context.window_manager.windows[0]
    a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]
    r = [x for x in a.regions if x.type == 'WINDOW'][0]
    with bpy.context.temp_override(window=w, area=a, region=r):
        bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(caminho)


def enquadrar(loc, dist, rot_x=60, rot_z=0, ortho=False):
    """aponta o viewport para loc, distância dist, rotação (graus)"""
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                r3 = a.spaces[0].region_3d
                r3.view_location = Vector(loc); r3.view_distance = dist
                from mathutils import Euler
                r3.view_rotation = Euler((math.radians(rot_x), 0, math.radians(rot_z)), 'XYZ').to_quaternion()
                r3.view_perspective = 'ORTHO' if ortho else 'PERSP'
                a.spaces[0].clip_start = 0.5; a.spaces[0].clip_end = 5000
                a.tag_redraw()


# ---------------------------------------------------------------- escada de agarrar (mesmas medidas do bairro / animação aprovada)
AGARRAR_PASSO, AGARRAR_AFASTA, AGARRAR_MEIA, AGARRAR_VAO = 0.25, 0.18, 0.22, 0.62


def escada_agarrar(nome, col, px, py, nx, ny, chao, topo, pai=None):
    """escada vertical de vergalhão: (px, py) ponto da face da parede, (nx, ny) normal para fora.
    Laterais r 0,02 a ±0,22 terminando RENTE ao piso do topo; degraus r 0,015 a cada 0,25 m contados do topo para baixo,
    a 0,18 m da parede; mãos-francesas a cada ~1,5 m + uma 0,12 abaixo do topo; sapatas no chão."""
    n = Vector((nx, ny, 0)).normalized(); tg = Vector((-n.y, n.x, 0))
    parede = Vector((px, py, 0)); plano = parede + n * AGARRAR_AFASTA
    degraus = int((topo - chao - 0.2) / AGARRAR_PASSO)
    bm = bmesh.new()
    for s in (-1, 1):
        b = plano + tg * (AGARRAR_MEIA * s)
        bm_tubo(bm, [(b.x, b.y, chao), (b.x, b.y, topo)], 0.02, 10)
        bm_caixa(bm, b.x - 0.05, b.x + 0.05, b.y - 0.05, b.y + 0.05, chao, chao + 0.02, 0)
        alturas = [chao + 0.35 + k * 1.5 for k in range(int((topo - chao - 0.6) / 1.5) + 1)] + [topo - 0.12]
        for z in alturas:
            w = b - n * AGARRAR_AFASTA
            bm_tubo(bm, [(b.x, b.y, z), (w.x + n.x * 0.004, w.y + n.y * 0.004, z)], 0.012, 6)
            c = w + n * 0.004
            bm_caixa_girada(bm, c.x, c.y, math.degrees(math.atan2(n.y, n.x)), 0.008, 0.07, z - 0.035, z + 0.035, 0)
    for m in range(1, degraus + 1):
        z = topo - AGARRAR_PASSO * m; a = plano - tg * AGARRAR_MEIA; b = plano + tg * AGARRAR_MEIA
        bm_tubo(bm, [(a.x, a.y, z), (b.x, b.y, z)], 0.015, 8)
    ob = objeto(nome, bm, mat("vergalhao_pintado"), col, pai)
    for k, v in (("escada_agarrar", True), ("px", px), ("py", py), ("nx", nx), ("ny", ny), ("chao", round(chao, 4)), ("topo", round(topo, 4)),
                 ("degraus", degraus), ("passo", AGARRAR_PASSO), ("afasta", AGARRAR_AFASTA), ("meia_largura", AGARRAR_MEIA)):
        ob[k] = v
    return ob
