# Gerador do Parque Solto (Reelo City) — roda DENTRO do Blender aberto (fila tools/parque/fila).
# Planta única em metros, eixo X = direita da vista de cima, Y = topo da imagem, Z = altura.
# Escala: interior do parque 300 x 200 m (travessia direta ~360 m = 69 s correndo a 5,2 m/s, Jogador.cs).
# Medidas de interação copiadas de cenarios/novo_mapa/02_correcoes_0310.blend:
#   degrau espelho 0,1875 / piso 0,27 (escadas_laje_plano.json), calçada z 0,10 sobre asfalto z 0,03,
#   rua 14 m, calçada 3 m (2,04 no bairro; aqui 3 m por ser avenida de parque), porta 1,21 x 2,27, janela 1,2 x 1,15,
#   palmeira 9 m, árvore 7–9,6 m copa 5–8 m. Jogador: cápsula r 0,32 h 1,84, stepOffset 0,20, slopeLimit 50.
import bpy, bmesh, math, random, json, os
from mathutils import Vector, Matrix

ESPELHO, PISO = 0.1875, 0.27
X0, X1, Y0, Y1 = -150.0, 150.0, -100.0, 100.0        # interior (linha da cerca)
CALC, RUA, PREDIOS = 3.0, 14.0, 24.0
Z_GRAMA, Z_CAMPO, Z_PISO, Z_ASF, Z_CALC = 0.0, 0.04, 0.08, 0.03, 0.15
# 02/12/2026 item 04: sem a faixa dos prédios e sem o anel da cerca (eram a "faixa azul", virados para baixo), o chão ali é a grama
# da cidade (y −0,08): prédio desce 0,10 (2 cm enterrado), cerca e pilares dos portões descem 0,08 (mesma folga de antes).
DZ_PREDIO_SEM_PISO, DZ_CERCA_SEM_ANEL = -0.10, -0.08
D = Vector((0.555, -0.832)); D.normalize()           # eixo da alameda (NO -> SE)
N = Vector((-D.y, D.x))                              # normal para o lado do campo (NE)
A_AX = Vector((-81.6, 73.6))                         # ponto do eixo da alameda
ALAMEDA_T = (22.0, 212.0); ALAMEDA_V = (-20.0, 20.0)
PALCO = Vector((-100.0, 62.0))
PORTOES = [("Portao_Principal", (34.0, Y0), "S", 8.0), ("Portao_Bosque_Sul", (-90.0, Y0), "S", 6.0),
           ("Portao_Bosque_Oeste", (X0, -10.0), "W", 6.0), ("Portao_Palco", (-110.0, Y1), "N", 6.0),
           ("Portao_Campo_Norte", (100.0, Y1), "N", 6.0), ("Portao_Lago", (X1, -40.0), "E", 6.0)]
RUAS_SAIDA = [("S", -90.0), ("S", 100.0), ("W", -10.0), ("W", 60.0), ("E", -40.0), ("E", 50.0), ("N", -110.0), ("N", 30.0), ("N", 100.0)]
rng = random.Random(7)

# ------------------------------------------------------------------ util 2D
def ax(t, v=0.0):
    return A_AX + D * t + N * v

def chaikin(pts, n=3, fechado=True):
    for _ in range(n):
        novo = []
        m = len(pts)
        rng_ = range(m) if fechado else range(m - 1)
        for i in rng_:
            p, q = Vector(pts[i]), Vector(pts[(i + 1) % m])
            novo += [p * 0.75 + q * 0.25, p * 0.25 + q * 0.75]
        if not fechado:
            novo = [Vector(pts[0])] + novo + [Vector(pts[-1])]
        pts = novo
    return [Vector(p) for p in pts]

def catmull(pts, seg=8, fechado=False):
    P = [Vector(p) for p in pts]
    out = []
    m = len(P)
    rngi = range(m) if fechado else range(m - 1)
    for i in rngi:
        p0 = P[(i - 1) % m] if fechado else P[max(i - 1, 0)]
        p1, p2 = P[i], P[(i + 1) % m]
        p3 = P[(i + 2) % m] if fechado else P[min(i + 2, m - 1)]
        for k in range(seg):
            t = k / seg
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    if not fechado:
        out.append(P[-1])
    return out

def offset_poly(pts, dist):
    """desloca polígono fechado (anti-horário) para fora por dist (bissetriz)."""
    m = len(pts); out = []
    for i in range(m):
        p0, p1, p2 = pts[i - 1], pts[i], pts[(i + 1) % m]
        e0 = (p1 - p0).normalized(); e1 = (p2 - p1).normalized()
        n0 = Vector((e0.y, -e0.x)); n1 = Vector((e1.y, -e1.x))
        b = (n0 + n1)
        if b.length < 1e-6:
            b = n1
        b.normalize()
        c = max(0.5, b.dot(n1))
        out.append(p1 + b * (dist / c))
    return out

def area(pts):
    return 0.5 * sum(pts[i].x * pts[(i + 1) % len(pts)].y - pts[(i + 1) % len(pts)].x * pts[i].y for i in range(len(pts)))

def anti_horario(pts):
    return pts if area(pts) > 0 else pts[::-1]

def dentro(p, poly):
    x, y = p.x, p.y; ok = False; m = len(poly)
    for i in range(m):
        a, b = poly[i], poly[(i + 1) % m]
        if (a.y > y) != (b.y > y):
            xi = a.x + (y - a.y) * (b.x - a.x) / (b.y - a.y)
            if xi > x: ok = not ok
    return ok

def dist_poly(p, poly):
    best = 1e9; m = len(poly)
    for i in range(m):
        a, b = poly[i], poly[(i + 1) % m]
        ab = b - a; t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
        best = min(best, (a + ab * t - p).length)
    return best

def dist_polilinha(p, pts):
    best = 1e9
    for i in range(len(pts) - 1):
        a, b = pts[i], pts[i + 1]
        ab = b - a; t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
        best = min(best, (a + ab * t - p).length)
    return best

def clip_rect(poly, x0, x1, y0, y1):
    def clip(pts, inside, inter):
        out = []
        for i in range(len(pts)):
            cur, prev = pts[i], pts[i - 1]
            if inside(cur):
                if not inside(prev): out.append(inter(prev, cur))
                out.append(cur)
            elif inside(prev):
                out.append(inter(prev, cur))
        return out
    def ix(a, b, x):
        t = (x - a.x) / (b.x - a.x); return Vector((x, a.y + (b.y - a.y) * t))
    def iy(a, b, y):
        t = (y - a.y) / (b.y - a.y); return Vector((a.x + (b.x - a.x) * t, y))
    poly = clip(poly, lambda p: p.x >= x0, lambda a, b: ix(a, b, x0))
    poly = clip(poly, lambda p: p.x <= x1, lambda a, b: ix(a, b, x1))
    poly = clip(poly, lambda p: p.y >= y0, lambda a, b: iy(a, b, y0))
    poly = clip(poly, lambda p: p.y <= y1, lambda a, b: iy(a, b, y1))
    return poly

def clip_meio_plano(poly, p0, nrm):
    """mantém o lado nrm·(p-p0) >= 0"""
    out = []
    f = lambda p: (p - p0).dot(nrm)
    for i in range(len(poly)):
        cur, prev = poly[i], poly[i - 1]
        fc, fp = f(cur), f(prev)
        if fc >= 0:
            if fp < 0:
                t = fp / (fp - fc); out.append(prev + (cur - prev) * t)
            out.append(cur)
        elif fp >= 0:
            t = fp / (fp - fc); out.append(prev + (cur - prev) * t)
    return out

def rect_arred(x0, x1, y0, y1, r, n=10):
    pts = []
    cantos = [((x1 - r, y1 - r), 0), ((x0 + r, y1 - r), 90), ((x0 + r, y0 + r), 180), ((x1 - r, y0 + r), 270)]
    for (cx, cy), a0 in cantos:
        for k in range(n + 1):
            a = math.radians(a0 + 90 * k / n)
            pts.append(Vector((cx + r * math.cos(a), cy + r * math.sin(a))))
    return pts

# ------------------------------------------------------------------ materiais / objetos
MATS = {}
def mat(nome, cor, rough=0.8, alpha=1.0, metal=0.0, emis=None):
    m = MATS.get(nome) or bpy.data.materials.get(nome)
    if m is None:
        m = bpy.data.materials.new(nome)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = (*cor, 1.0)
        bsdf.inputs["Roughness"].default_value = rough
        bsdf.inputs["Metallic"].default_value = metal
        bsdf.inputs["Alpha"].default_value = alpha
        if emis:
            bsdf.inputs["Emission Color"].default_value = (*emis, 1.0)
            bsdf.inputs["Emission Strength"].default_value = 2.0
        m.diffuse_color = (*cor, alpha)
        m.roughness = rough; m.metallic = metal
        if alpha < 1.0:
            m.surface_render_method = 'BLENDED' if hasattr(m, "surface_render_method") else None
    MATS[nome] = m
    return m

def hexc(h):
    h = h.lstrip("#"); return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))

def cor_srgb(h):
    """hex sRGB -> linear"""
    return tuple((c / 12.92) if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in hexc(h))

def M(nome):
    tabela = {
        "grama": ("Grama_parque", "#6f9a2e"), "campo": ("Grama_campo", "#8cb531"), "piso": ("Piso_pedra_creme", "#e3c9a0"),
        "piso2": ("Piso_pedra_laranja", "#d9834a"), "piso3": ("Piso_pedra_cinza", "#b7b0a4"), "borda": ("Piso_borda_terracota", "#b4563a"),
        "asfalto": ("Asfalto", "#4a4a4c"), "faixa": ("Faixa_branca", "#e9e9e6"), "calcada": ("Calcada", "#cfc3b2"), "meiofio": ("Meio_fio", "#b5ada0"),
        "madeira": ("Madeira_deck", "#b8773a"), "madeira2": ("Madeira_clara", "#d2a267"), "metal": ("Metal_preto", "#2a2a2c"),
        "pedra": ("Pedra_bege", "#d9c39a"), "concreto": ("Concreto_claro", "#d8d2c4"), "lona": ("Lona_branca", "#f2efe6"),
        "tronco": ("Tronco", "#6b4a2b"), "folha1": ("Copa_verde", "#4f8f2a"), "folha2": ("Copa_verde_claro", "#78b53a"), "folha3": ("Copa_verde_escuro", "#3e7a28"),
        "jacaranda": ("Copa_jacaranda", "#a86be0"), "palma": ("Folha_palmeira", "#5da035"), "coco": ("Coco", "#8a6a2a"),
        "agua": ("Agua_lago", "#3f9db0"), "fundo": ("Fundo_lago", "#5d7a55"), "rocha": ("Rocha", "#a89a86"), "terra": ("Terra_canteiro", "#6e4f32"),
        "arbusto": ("Arbusto", "#4b8c32"), "flor_rosa": ("Flor_rosa", "#e86aa0"), "flor_verm": ("Flor_vermelha", "#d9403a"), "flor_amar": ("Flor_amarela", "#f2c53d"),
        "parede": ("Pavilhao_parede", "#e9dcc3"), "laje": ("Pavilhao_laje", "#b9b2a4"), "porta_amar": ("Porta_amarela", "#e8b63a"), "porta_cinza": ("Porta_cinza", "#6f7378"),
        "vidro": ("Vidro", "#5c7f93"), "lampada": ("Lampada", "#fff1b8"), "pilar": ("Pilar_cerca", "#e1cfa6"),
    }
    nome_m, cor = tabela[nome]
    extra = {}
    if nome == "agua": extra = dict(alpha=0.75, rough=0.15)
    if nome == "vidro": extra = dict(rough=0.2)
    if nome == "metal": extra = dict(rough=0.5, metal=0.4)
    if nome == "lampada": extra = dict(emis=cor_srgb("#ffe9a8"))
    return mat(nome_m, cor_srgb(cor), **extra)

def mat_lona(cor_hex, nome):
    return mat("Lona_" + nome, cor_srgb(cor_hex), rough=0.7)

def colecao(nome, pai=None):
    c = bpy.data.collections.get(nome)
    if c is None:
        c = bpy.data.collections.new(nome)
        (pai or bpy.context.scene.collection).children.link(c)
    return c

def empty(nome, loc, col, parent=None):
    e = bpy.data.objects.new(nome, None)
    e.empty_display_type = 'PLAIN_AXES'; e.empty_display_size = 1.0
    e.location = loc
    col.objects.link(e)
    if parent:
        e.parent = parent
        e.matrix_parent_inverse = Matrix.Translation(parent.location).inverted()
    return e

class Malha:
    """acumula geometria em coordenadas de MUNDO; vira um objeto com pivô em `pivo`."""
    def __init__(self):
        self.v = []; self.f = []; self.fm = []; self.mats = []
    def mi(self, m):
        if m not in self.mats: self.mats.append(m)
        return self.mats.index(m)
    def add(self, verts, faces, m):
        b = len(self.v); mi = self.mi(m)
        self.v += [Vector(x) for x in verts]
        self.f += [tuple(b + i for i in fc) for fc in faces]
        self.fm += [mi] * len(faces)
    def prisma(self, pts2d, z0, z1, m, m_topo=None, tampa_baixo=True, lados=True):
        pts = anti_horario([Vector(p) for p in pts2d]); k = len(pts)
        verts = [(p.x, p.y, z0) for p in pts] + [(p.x, p.y, z1) for p in pts]
        faces = [tuple(range(k, 2 * k))]; mats = [m_topo or m]
        if tampa_baixo: faces.append(tuple(range(k))[::-1]); mats.append(m)
        if lados:
            for i in range(k):
                j = (i + 1) % k; faces.append((i, j, k + j, k + i)); mats.append(m)
        for fc, mm in zip(faces, mats):
            self.add([], [], mm)  # garante material
        b = len(self.v); self.v += [Vector(x) for x in verts]
        for fc, mm in zip(faces, mats):
            self.f.append(tuple(b + i for i in fc)); self.fm.append(self.mi(mm))
    def caixa(self, cx, cy, z0, sx, sy, sz, m, rot=0.0):
        c, s = math.cos(rot), math.sin(rot)
        pts = [(-sx / 2, -sy / 2), (sx / 2, -sy / 2), (sx / 2, sy / 2), (-sx / 2, sy / 2)]
        pts = [(cx + x * c - y * s, cy + x * s + y * c) for x, y in pts]
        self.prisma(pts, z0, z0 + sz, m)
    def cilindro(self, cx, cy, z0, r0, h, m, n=12, r1=None, tampa=True):
        r1 = r0 if r1 is None else r1
        base = [(cx + r0 * math.cos(2 * math.pi * i / n), cy + r0 * math.sin(2 * math.pi * i / n), z0) for i in range(n)]
        topo = [(cx + r1 * math.cos(2 * math.pi * i / n), cy + r1 * math.sin(2 * math.pi * i / n), z0 + h) for i in range(n)]
        faces = [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
        if tampa: faces += [tuple(range(n))[::-1], tuple(range(n, 2 * n))]
        self.add(base + topo, faces, m)
    def esfera(self, c, r, m, sub=1, esc=(1, 1, 1)):
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
        verts = [(c[0] + v.co.x * esc[0], c[1] + v.co.y * esc[1], c[2] + v.co.z * esc[2]) for v in bm.verts]
        bm.verts.index_update()
        faces = [tuple(v.index for v in f.verts) for f in bm.faces]
        bm.free(); self.add(verts, faces, m)
    def faixa(self, esq, dir_, z, m, z_lado=None, m_lado=None):
        """tapete entre duas polilinhas (mesmo nº de pontos); se z_lado: paredes laterais até z_lado."""
        k = len(esq); b = len(self.v)
        self.v += [Vector((p.x, p.y, z)) for p in esq] + [Vector((p.x, p.y, z)) for p in dir_]
        mi = self.mi(m)
        for i in range(k - 1):
            q = (b + i, b + i + 1, b + k + i + 1, b + k + i)
            # 02/12/2026 item 04: tampo SEMPRE para cima (o Piso_quarteiroes e a Calcada_interna saíam 100 % virados para baixo:
            # o material de calçada é de dupla face e acendia "por baixo" = a faixa azul que o Eduardo mandou tirar).
            p0, p1, p2 = self.v[q[0]], self.v[q[1]], self.v[q[2]]
            if (p1 - p0).cross(p2 - p0).z < 0: q = q[::-1]
            self.f.append(q); self.fm.append(mi)
        if z_lado is not None:
            ml = self.mi(m_lado or m); b2 = len(self.v)
            self.v += [Vector((p.x, p.y, z_lado)) for p in esq] + [Vector((p.x, p.y, z_lado)) for p in dir_]
            for i in range(k - 1):
                self.f.append((b + i + 1, b + i, b2 + i, b2 + i + 1)); self.fm.append(ml)
                self.f.append((b + k + i, b + k + i + 1, b2 + k + i + 1, b2 + k + i)); self.fm.append(ml)
    def objeto(self, nome, col, pivo=(0, 0, 0), parent=None):
        pv = Vector(pivo)
        me = bpy.data.meshes.new(nome)
        me.from_pydata([v - pv for v in self.v], [], self.f)
        for m in self.mats: me.materials.append(m)
        for p, i in zip(me.polygons, self.fm): p.material_index = i
        me.validate(); me.update()
        ob = bpy.data.objects.new(nome, me); ob.location = pv
        col.objects.link(ob)
        if parent:
            ob.parent = parent
            ob.matrix_parent_inverse = Matrix.Translation(parent.location).inverted()
        return ob

# ------------------------------------------------------------------ planta
def planta():
    campo = rect_arred(-60, 138, -50, 86, 28, 12)
    campo = clip_meio_plano(campo, Vector((-60, 88)), N)       # chanfro SO paralelo à alameda
    campo = chaikin(campo, 2)
    campo = anti_horario(campo)
    contorno = offset_poly(campo, 6.0)
    lago = chaikin([Vector(p) for p in [(76, -72), (82, -63), (94, -61), (106, -66), (116, -63), (122, -70), (122, -82), (116, -92), (102, -95), (86, -93), (74, -84)]], 3)
    lago = anti_horario(lago)
    # alameda (faixa retangular no eixo D), recortada no interior
    t0, t1 = ALAMEDA_T; v0, v1 = ALAMEDA_V
    alameda = [ax(t0, v0), ax(t1, v0), ax(t1, v1), ax(t0, v1)]
    alameda = clip_rect(anti_horario(alameda), X0, X1, Y0 + 3.0, Y1)
    # praça do palco: semicírculo em frente ao palco + ligação ao portão do palco
    # trilha do bosque: circuito fechado + ligações
    bosque_loop = [(-128, 40), (-100, 10), (-112, -30), (-95, -70), (-60, -78), (-30, -60), (-40, -20), (-70, 5), (-98, 35), (-125, 60), (-138, 55)]
    bosque_loop = catmull(bosque_loop, 8, fechado=True)
    lig = {
        "Trilha_Oeste": catmull([(X0 + 0.5, -10), (-135, -12), (-118, -22)], 8),
        "Trilha_Sul": catmull([(-90, Y0 + 0.5), (-92, -84), (-96, -70)], 6),
        "Trilha_Alameda_1": catmull([(-40, -20), (-25, -22), ax(150, -20.5)], 6),
        "Trilha_Alameda_2": catmull([(-70, 5), (-55, 20), ax(60, -20.5)], 6),
        "Trilha_Palco": catmull([(-125, 60), (-120, 85), (-110, Y1 - 0.5)], 6),
    }
    return dict(campo=campo, contorno=contorno, lago=lago, alameda=alameda, bosque_loop=bosque_loop, lig=lig)

PL = None
def pl():
    global PL
    if PL is None: PL = planta()
    return PL

# ------------------------------------------------------------------ etapas
def limpar_colecao(nome):
    c = bpy.data.collections.get(nome)
    if c:
        for o in list(c.all_objects):
            bpy.data.objects.remove(o, do_unlink=True)
        for ch in list(c.children):
            bpy.data.collections.remove(ch)
        bpy.data.collections.remove(c)

def etapa_chao():
    limpar_colecao("Chao")
    cc = colecao("Chao"); P = pl()
    # terreno gramado do parque inteiro
    # terreno gramado com furo no lago (scanfill entre o retângulo e o contorno do lago)
    bm = bmesh.new(); lagof = offset_poly(P["lago"], 0.5)
    ext = [bm.verts.new((x, y, Z_GRAMA)) for x, y in [(X0, Y0), (X1, Y0), (X1, Y1), (X0, Y1)]]
    inn = [bm.verts.new((q.x, q.y, Z_GRAMA)) for q in lagof]
    es = [bm.edges.new((ext[i], ext[(i + 1) % 4])) for i in range(4)] + [bm.edges.new((inn[i], inn[(i + 1) % len(inn)])) for i in range(len(inn))]
    bmesh.ops.triangle_fill(bm, use_beauty=True, use_dissolve=False, edges=es, normal=(0, 0, 1))
    for f in bm.faces:
        if f.normal.z < 0: f.normal_flip()
    me = bpy.data.meshes.new("Terreno_parque"); bm.to_mesh(me); bm.free()
    me.materials.append(M("grama"))
    ob = bpy.data.objects.new("Terreno_parque", me); cc.objects.link(ob)
    m = Malha(); k = len(lagof)
    m.add([(q.x, q.y, -1.0) for q in lagof] + [(q.x, q.y, Z_GRAMA) for q in lagof], [((i + 1) % k, i, k + i, k + (i + 1) % k) for i in range(k)], M("terra"))
    m.objeto("Terreno_borda_lago", cc)
    # calçadas (anel externo e passeios das ruas de saída) e asfalto
    cx0, cx1, cy0, cy1 = X0 - CALC, X1 + CALC, Y0 - CALC, Y1 + CALC
    rx0, rx1, ry0, ry1 = cx0 - RUA, cx1 + RUA, cy0 - RUA, cy1 + RUA
    ex0, ex1, ey0, ey1 = rx0 - CALC, rx1 + CALC, ry0 - CALC, ry1 + CALC
    # 02/12/2026 item 04: o anel "Calcada_interna" (junto da cerca) era a faixa azul que o Eduardo mandou tirar do mapa
    # ("isso não deveria nem existir"). APAGADO da cena; não é mais criado aqui. Não recriar.
    m = Malha()
    m.faixa([Vector((rx0, ry0)), Vector((rx1, ry0)), Vector((rx1, ry1)), Vector((rx0, ry1)), Vector((rx0, ry0))],
            [Vector((ex0, ey0)), Vector((ex1, ey0)), Vector((ex1, ey1)), Vector((ex0, ey1)), Vector((ex0, ey0))], Z_CALC, M("calcada"), z_lado=-0.1, m_lado=M("meiofio"))
    m.objeto("Calcada_externa", cc)
    m = Malha()
    m.faixa([Vector((cx0, cy0)), Vector((cx1, cy0)), Vector((cx1, cy1)), Vector((cx0, cy1)), Vector((cx0, cy0))],
            [Vector((rx0, ry0)), Vector((rx1, ry0)), Vector((rx1, ry1)), Vector((rx0, ry1)), Vector((rx0, ry0))], Z_ASF, M("asfalto"), z_lado=-0.1)
    m.objeto("Rua_anel_asfalto", cc)
    # ruas de saída (tocos de 14 m até o limite da faixa de prédios) + calçadas laterais
    for i, (lado, pos) in enumerate(RUAS_SAIDA):
        m = Malha(); mc = Malha()
        L = PREDIOS + CALC + 2.0
        if lado in "NS":
            y_a = ry1 if lado == "N" else ry0; y_b = y_a + (L if lado == "N" else -L)
            ya, yb = min(y_a, y_b), max(y_a, y_b)
            m.prisma([(pos - RUA / 2, ya), (pos + RUA / 2, ya), (pos + RUA / 2, yb), (pos - RUA / 2, yb)], -0.1, Z_ASF, M("asfalto"))
            for sgn in (-1, 1):
                xa = pos + sgn * RUA / 2; xb = xa + sgn * CALC
                mc.prisma([(min(xa, xb), ya), (max(xa, xb), ya), (max(xa, xb), yb), (min(xa, xb), yb)], -0.1, Z_CALC, M("calcada"))
        else:
            x_a = rx1 if lado == "E" else rx0; x_b = x_a + (L if lado == "E" else -L)
            xa, xb = min(x_a, x_b), max(x_a, x_b)
            m.prisma([(xa, pos - RUA / 2), (xb, pos - RUA / 2), (xb, pos + RUA / 2), (xa, pos + RUA / 2)], -0.1, Z_ASF, M("asfalto"))
            for sgn in (-1, 1):
                ya = pos + sgn * RUA / 2; yb = ya + sgn * CALC
                mc.prisma([(xa, min(ya, yb)), (xb, min(ya, yb)), (xb, max(ya, yb)), (xa, max(ya, yb))], -0.1, Z_CALC, M("calcada"))
        m.objeto(f"Rua_saida_{lado}{i + 1}", cc); mc.objeto(f"Calcada_saida_{lado}{i + 1}", cc)
    # faixas de pedestres (nos portões e nas saídas) e linha central tracejada
    mf = Malha(); zf = Z_ASF + 0.004
    def zebra(cx, cy, horizontal, comp):
        # listras de 0,5 m a cada 1 m, atravessando a rua (comp = largura da rua)
        for k in range(-3, 4):
            if horizontal:  # faixa atravessa rua horizontal (norte/sul): listras paralelas à rua
                mf.prisma([(cx + k * 1.0 - 0.25, cy - comp / 2), (cx + k * 1.0 + 0.25, cy - comp / 2), (cx + k * 1.0 + 0.25, cy + comp / 2), (cx + k * 1.0 - 0.25, cy + comp / 2)], zf - 0.002, zf, M("faixa"), tampa_baixo=False, lados=False)
            else:
                mf.prisma([(cx - comp / 2, cy + k * 1.0 - 0.25), (cx + comp / 2, cy + k * 1.0 - 0.25), (cx + comp / 2, cy + k * 1.0 + 0.25), (cx - comp / 2, cy + k * 1.0 + 0.25)], zf - 0.002, zf, M("faixa"), tampa_baixo=False, lados=False)
    for nome, (px, py), lado, larg in PORTOES:
        if lado == "S": zebra(px, cy0 - RUA / 2, True, RUA)
        elif lado == "N": zebra(px, cy1 + RUA / 2, True, RUA)
        elif lado == "W": zebra(cx0 - RUA / 2, py, False, RUA)
        else: zebra(cx1 + RUA / 2, py, False, RUA)
    for lado, pos in RUAS_SAIDA:   # faixa atravessando o toco, junto do anel
        if lado == "N": zebra(pos, ry1 + 4.5, False, RUA)
        elif lado == "S": zebra(pos, ry0 - 4.5, False, RUA)
        elif lado == "W": zebra(rx0 - 4.5, pos, True, RUA)
        else: zebra(rx1 + 4.5, pos, True, RUA)
    mf.objeto("Faixas_pedestres", cc)
    ml = Malha()
    def tracos(a, b, eixo):
        n = int((b - a) // 4)
        for k in range(n):
            s = a + k * 4 + 1
            if eixo == "x": ml.prisma([(s, -0.08), (s + 2, -0.08), (s + 2, 0.08), (s, 0.08)], zf - 0.002, zf, M("faixa"), tampa_baixo=False, lados=False)
    # linhas centrais do anel (em x para N/S, em y para E/W)
    for yy in ((cy0 + ry0) / 2, (cy1 + ry1) / 2):
        n = int((rx1 - rx0) // 4)
        for k in range(n):
            s = rx0 + k * 4 + 1
            ml.prisma([(s, yy - 0.08), (s + 2, yy - 0.08), (s + 2, yy + 0.08), (s, yy + 0.08)], zf - 0.002, zf, M("faixa"), tampa_baixo=False, lados=False)
    for xx in ((cx0 + rx0) / 2, (cx1 + rx1) / 2):
        n = int((ry1 - ry0) // 4)
        for k in range(n):
            s = ry0 + k * 4 + 1
            ml.prisma([(xx - 0.08, s), (xx + 0.08, s), (xx + 0.08, s + 2), (xx - 0.08, s + 2)], zf - 0.002, zf, M("faixa"), tampa_baixo=False, lados=False)
    ml.objeto("Linhas_rua", cc)
    print("chao ok")

def etapa_campo():
    limpar_colecao("Campo"); limpar_colecao("Caminhos")
    P = pl(); cc = colecao("Campo"); cm = colecao("Caminhos")
    m = Malha(); m.prisma(P["campo"], Z_GRAMA - 0.05, Z_CAMPO, M("campo"))
    m.objeto("Gramado_campo", cc)
    # contorno pavimentado (6 m) com borda terracota de 0,5 m dos dois lados
    camp, cont = P["campo"], P["contorno"]
    fech = lambda L: L + [L[0]]
    m = Malha()
    m.faixa(fech(offset_poly(camp, 0.5)), fech(offset_poly(camp, 5.5)), Z_PISO, M("piso"), z_lado=-0.05, m_lado=M("piso"))
    m.faixa(fech(camp), fech(offset_poly(camp, 0.5)), Z_PISO, M("borda"))
    m.faixa(fech(offset_poly(camp, 5.5)), fech(cont), Z_PISO, M("borda"))
    m.objeto("Contorno_campo", cm)
    # alameda: grade de 2 m com padrão geométrico (3 tons) + bordas
    t0, t1 = ALAMEDA_T; v0, v1 = ALAMEDA_V
    m = Malha(); base = Malha()
    base.prisma(P["alameda"], Z_GRAMA - 0.05, Z_PISO - 0.04, M("piso"))
    base.objeto("Alameda_base", cm)
    cel = 2.0
    nt = int((t1 - t0) / cel); nv = int((v1 - v0) / cel)
    for i in range(nt):
        for j in range(nv):
            ta, tb = t0 + i * cel, t0 + (i + 1) * cel; va, vb = v0 + j * cel, v0 + (j + 1) * cel
            quad = [ax(ta, va), ax(tb, va), ax(tb, vb), ax(ta, vb)]
            quad = clip_rect(quad, X0, X1, Y0 + 3.0, Y1)
            if len(quad) < 3: continue
            # mosaico em ondas largas (vista de cima): faixa central cinza, laços laranja/terracota sobre creme
            tc, vc = ta + cel / 2, va + cel / 2
            onda = math.sin(tc / 9.0) * 7.0
            d1 = abs(vc - onda); d2 = abs(vc + onda)
            if abs(vc) < 2.2: mm = M("piso3")
            elif min(d1, d2) < 1.1: mm = M("piso2")
            elif min(d1, d2) < 2.1: mm = M("borda") if (i + j) % 3 == 0 else M("piso2")
            else: mm = M("piso") if (i * 7 + j * 3) % 11 else M("piso3")
            m.prisma(quad, Z_PISO - 0.03, Z_PISO, mm, tampa_baixo=False, lados=False)
    m.objeto("Alameda_piso", cm)
    # praça do palco (círculo r 26 m em volta do anfiteatro, só a metade SE + anel)
    m = Malha(); fd = math.atan2(D.y, D.x)
    praca = [PALCO + Vector((math.cos(2 * math.pi * k / 48) * 27, math.sin(2 * math.pi * k / 48) * 27)) for k in range(48)]
    praca = clip_rect(anti_horario(praca), X0 + 3, X1, Y0, Y1 - 3)
    m.prisma(praca, Z_GRAMA - 0.05, Z_PISO, M("piso"))
    m.objeto("Praca_palco", cm)
    # trilhas do bosque (3,5 m) e ligações (3 m)
    def trilha(nome, pts, larg, fechado=False):
        L = pts + ([pts[0]] if fechado else [])
        esq, dir_ = [], []
        for i in range(len(L)):
            a = L[max(i - 1, 0)] if not fechado else L[i - 1 if i > 0 else -2]
            b = L[min(i + 1, len(L) - 1)] if not fechado else L[(i + 1) % (len(L) - 1) if i < len(L) - 1 else 1]
            t = (b - a).normalized(); nn = Vector((-t.y, t.x))
            esq.append(L[i] + nn * larg / 2); dir_.append(L[i] - nn * larg / 2)
        mm = Malha(); mm.faixa(esq, dir_, Z_PISO, M("piso"), z_lado=-0.05, m_lado=M("borda"))
        mm.objeto(nome, cm)
    trilha("Trilha_bosque_circuito", P["bosque_loop"], 3.5, fechado=True)
    for nome, pts in P["lig"].items():
        trilha(nome, pts, 3.0)
    # passeio em volta do lago (2,5 m) e ligação ao contorno e ao pavilhão
    lago = P["lago"]
    m = Malha(); m.faixa(fech(offset_poly(lago, 1.0)), fech(offset_poly(lago, 3.5)), Z_PISO, M("piso"), z_lado=-0.05, m_lado=M("borda"))
    m.objeto("Passeio_lago", cm)
    trilha("Ligacao_lago_contorno", catmull([(98, -58.5), (98, -54), (98, -50)], 4), 3.0)
    trilha("Ligacao_portao_lago", catmull([(X1 - 0.5, -40), (138, -44), (128, -56)], 6), 3.0)
    trilha("Ligacao_pavilhao", catmull([(130, -66), (130, -60), (128, -55)], 4), 3.0)
    trilha("Ligacao_portao_norte", catmull([(100, Y1 - 0.5), (100, 96), (100, 92.5)], 4), 4.0)
    print("campo/caminhos ok")

# ------------------------------------------------------------------ mobiliário
def poste(nome, p, col, h=3.6, parent=None):
    m = Malha(); x, y = p.x, p.y
    m.cilindro(x, y, 0.0, 0.22, 0.45, M("metal"), n=10, r1=0.14)
    m.cilindro(x, y, 0.45, 0.07, h - 0.45, M("metal"), n=8, r1=0.05)
    m.caixa(x, y, h, 0.22, 0.22, 0.06, M("metal"))
    m.caixa(x, y, h + 0.06, 0.34, 0.34, 0.42, M("lampada"))
    # tampa piramidal
    b = len(m.v); mi = m.mi(M("metal"))
    m.v += [Vector((x - 0.2, y - 0.2, h + 0.48)), Vector((x + 0.2, y - 0.2, h + 0.48)), Vector((x + 0.2, y + 0.2, h + 0.48)), Vector((x - 0.2, y + 0.2, h + 0.48)), Vector((x, y, h + 0.78))]
    for i in range(4):
        m.f.append((b + i, b + (i + 1) % 4, b + 4)); m.fm.append(mi)
    m.f.append((b + 3, b + 2, b + 1, b + 0)); m.fm.append(mi)
    return m.objeto(nome, col, pivo=(x, y, 0), parent=parent)

def banco(nome, p, ang, col, parent=None):
    """banco de madeira 1,8 m; frente virada para o ângulo `ang`."""
    m = Malha(); x, y = p.x, p.y
    c, s = math.cos(ang), math.sin(ang)
    def loc(u, v): return (x + u * c - v * s, y + u * s + v * c)   # u = lateral, v = frente(+)
    for u in (-0.8, 0.8):           # pés de ferro
        for v in (-0.15, 0.15):
            px, py = loc(u, v); m.caixa(px, py, 0.0, 0.06, 0.06, 0.45, M("metal"), rot=ang)
        px, py = loc(u, -0.2); m.caixa(px, py, 0.45, 0.06, 0.06, 0.5, M("metal"), rot=ang)
    for v in (-0.17, 0.0, 0.17):    # assento 3 ripas
        px, py = loc(0, v); m.caixa(px, py, 0.45, 1.8, 0.14, 0.04, M("madeira2"), rot=ang)
    for zz in (0.6, 0.78):          # encosto 2 ripas
        px, py = loc(0, -0.2); m.caixa(px, py, zz, 1.8, 0.04, 0.12, M("madeira2"), rot=ang)
    return m.objeto(nome, col, pivo=(x, y, 0), parent=parent)

def mesa_bancos(nome, p, ang, col, parent):
    m = Malha(); x, y = p.x, p.y; c, s = math.cos(ang), math.sin(ang)
    def loc(u, v): return (x + u * c - v * s, y + u * s + v * c)
    px, py = loc(0, 0); m.caixa(px, py, 0.72, 1.8, 0.8, 0.05, M("madeira2"), rot=ang)
    for u in (-0.7, 0.7):
        for v in (-0.3, 0.3):
            px, py = loc(u, v); m.caixa(px, py, 0.0, 0.08, 0.08, 0.72, M("madeira"), rot=ang)
    for v in (-0.75, 0.75):
        px, py = loc(0, v); m.caixa(px, py, 0.42, 1.8, 0.3, 0.05, M("madeira2"), rot=ang)
        for u in (-0.7, 0.7):
            px, py = loc(u, v); m.caixa(px, py, 0.0, 0.08, 0.08, 0.42, M("madeira"), rot=ang)
    return m.objeto(nome, col, pivo=(x, y, 0), parent=parent)

def arvore_proc(nome, p, col, tipo="verde", h=None, parent=None):
    m = Malha(); x, y = p.x, p.y
    h = h or rng.uniform(6.5, 9.0)
    ht = h * 0.42
    m.cilindro(x, y, 0.0, 0.32, ht, M("tronco"), n=8, r1=0.2)
    # 2 galhos
    for k in range(2):
        a = rng.uniform(0, 6.28); gx, gy = x + math.cos(a) * 0.8, y + math.sin(a) * 0.8
        m.cilindro((x + gx) / 2, (y + gy) / 2, ht * 0.8, 0.12, ht * 0.5, M("tronco"), n=6, r1=0.06)
    cop = {"verde": ["folha1", "folha2", "folha3"], "jacaranda": ["jacaranda"]}[tipo]
    rc = h * 0.34
    m.esfera((x, y, ht + rc * 0.7), rc, M(rng.choice(cop)), sub=1, esc=(1, 1, 0.85))
    for k in range(4):
        a = rng.uniform(0, 6.28); d = rc * 0.55
        m.esfera((x + math.cos(a) * d, y + math.sin(a) * d, ht + rc * rng.uniform(0.4, 1.0)), rc * rng.uniform(0.55, 0.75), M(rng.choice(cop)), sub=1)
    return m.objeto(nome, col, pivo=(x, y, 0), parent=parent)

def palmeira_proc(nome, p, col, h=None, parent=None):
    m = Malha(); x, y = p.x, p.y
    h = h or rng.uniform(6.0, 9.0)
    incl = rng.uniform(0, 6.28); k_incl = rng.uniform(0.0, 0.08)
    seg = 8; pts = []
    for i in range(seg + 1):
        z = h * i / seg; dx = math.cos(incl) * k_incl * z * z / h; dy = math.sin(incl) * k_incl * z * z / h
        pts.append((x + dx, y + dy, z))
    n = 8
    for i in range(seg):
        (x0, y0, z0), (x1, y1, z1) = pts[i], pts[i + 1]
        r0 = 0.3 - 0.1 * i / seg; r1 = 0.3 - 0.1 * (i + 1) / seg
        base = [(x0 + r0 * math.cos(2 * math.pi * j / n), y0 + r0 * math.sin(2 * math.pi * j / n), z0) for j in range(n)]
        topo = [(x1 + r1 * math.cos(2 * math.pi * j / n), y1 + r1 * math.sin(2 * math.pi * j / n), z1) for j in range(n)]
        faces = [(j, (j + 1) % n, n + (j + 1) % n, n + j) for j in range(n)]
        if i == 0: faces.append(tuple(range(n))[::-1])
        if i == seg - 1: faces.append(tuple(range(n, 2 * n)))
        m.add(base + topo, faces, M("tronco"))
    tx, ty, tz = pts[-1]
    for k in range(3):
        a = rng.uniform(0, 6.28); m.esfera((tx + math.cos(a) * 0.25, ty + math.sin(a) * 0.25, tz - 0.1), 0.18, M("coco"), sub=0)
    nf = 9
    for k in range(nf):
        a = 2 * math.pi * k / nf + rng.uniform(-0.2, 0.2); L = rng.uniform(2.6, 3.4); ca, sa = math.cos(a), math.sin(a)
        verts = []; segs = 6
        for i in range(segs + 1):
            u = i / segs; r = u * L; zz = tz + 0.3 + math.sin(u * 1.1) * 1.2 - u * u * 2.2
            w = 0.45 * math.sin(math.pi * min(1.0, u + 0.15))
            cx, cy = tx + ca * r, ty + sa * r
            verts += [(cx - sa * w, cy + ca * w, zz), (cx + sa * w, cy - ca * w, zz)]
        faces = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(segs)]
        m.add(verts, faces, M("palma"))
        m.add(verts, [tuple(reversed(f)) for f in faces], M("palma"))
    return m.objeto(nome, col, pivo=(x, y, 0), parent=parent)

def arbusto_proc(nome, p, col, flores=True, parent=None, r=None):
    m = Malha(); x, y = p.x, p.y; r = r or rng.uniform(0.6, 1.1)
    m.esfera((x, y, r * 0.55), r, M("arbusto"), sub=1, esc=(1, 1, 0.7))
    m.esfera((x + r * 0.5, y + r * 0.2, r * 0.45), r * 0.7, M("arbusto"), sub=1, esc=(1, 1, 0.7))
    if flores:
        fl = rng.choice(["flor_rosa", "flor_verm", "flor_amar"])
        for k in range(6):
            a = rng.uniform(0, 6.28); d = rng.uniform(0, r * 0.9)
            m.esfera((x + math.cos(a) * d, y + math.sin(a) * d, r * 0.55 + r * 0.6), 0.12, M(fl), sub=0)
    return m.objeto(nome, col, pivo=(x, y, 0), parent=parent)

def canteiro(nome, p, rx, ry, col, ang=0.0, n_arb=4):
    e = empty(nome, (p.x, p.y, 0), col)
    m = Malha(); k = 24
    pts = [(p.x + math.cos(2 * math.pi * i / k + ang) * rx, p.y + math.sin(2 * math.pi * i / k + ang) * ry) for i in range(k)]
    m.prisma(pts, 0.0, 0.42, M("pedra"), m_topo=M("terra"))
    pts2 = [(p.x + math.cos(2 * math.pi * i / k + ang) * (rx - 0.25), p.y + math.sin(2 * math.pi * i / k + ang) * (ry - 0.25)) for i in range(k)]
    m.prisma(pts2, 0.42, 0.43, M("terra"), tampa_baixo=False, lados=False)
    m.objeto(nome + "_mureta", col, pivo=(p.x, p.y, 0), parent=e)
    for i in range(n_arb):
        a = rng.uniform(0, 6.28); u = rng.uniform(0.1, 0.6)
        q = Vector((p.x + math.cos(a) * rx * u, p.y + math.sin(a) * ry * u))
        r = rng.uniform(0.45, 0.8)
        fl = rng.choice(["flor_rosa", "flor_verm", "flor_amar"])
        rot = 0.0
        for kk in range(4):
            aa = rng.uniform(0, 6.28); d = rng.uniform(0, r * 0.8); rot += aa
        planta_asset(f"{nome}_planta_{i + 1}", q, col, h=0.9 + r, rot=rot, flor=fl, z=0.43, parent=e, n=i)
    return e


# ------------------------------------------------------------------ instâncias dos assets do 02_correcoes_0310 (coleção Biblioteca_assets)
LIB_H = {"LIB_Arvore_A": 7.15, "LIB_Arvore_B": 10.74, "LIB_Arvore_Willow": 8.85, "LIB_Arbusto_A": 1.98, "LIB_Arbusto_B": 2.04, "LIB_Palmeira": 9.44, "LIB_Poste_rua": 9.0, "LIB_Poste_rua_caixa": 9.0, "LIB_Palmeira3D_1": 9.6, "LIB_Palmeira3D_2": 9.6, "LIB_Palmeira3D_3": 9.6, "LIB_ArvoreGLB_1": 9.0, "LIB_ArvoreGLB_2": 9.0, "LIB_ArvoreGLB_3": 9.0, "LIB_ArvoreGLB_4": 9.0, "LIB_PalmeiraGLB": 9.0}

def inst(nome, lib, p, col, h=None, rot=None, parent=None, z=0.0):
    me = bpy.data.objects[lib].data
    ob = bpy.data.objects.new(nome, me)
    ob.location = (p.x, p.y, z)
    ob.rotation_euler = (0, 0, rng.uniform(0, 6.283) if rot is None else rot)
    if h: ob.scale = (h / LIB_H[lib],) * 3
    col.objects.link(ob)
    if parent:
        ob.parent = parent
        ob.matrix_parent_inverse = Matrix.Translation(parent.location).inverted()
    return ob

def folha_tingida(base, nome, cor_hex):
    """cópia do material de folha do asset com a imagem multiplicada por uma cor (jacarandá roxo, arbusto florido)."""
    m = bpy.data.materials.get(nome)
    if m: return m
    m = base.copy(); m.name = nome; nt = m.node_tree
    bs = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    if bs.inputs["Base Color"].is_linked:
        lk = bs.inputs["Base Color"].links[0]; src = lk.from_socket
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1.0
        c = cor_srgb(cor_hex); mx.inputs[7].default_value = (c[0] * 1.6, c[1] * 1.6, c[2] * 1.6, 1)
        nt.links.new(src, mx.inputs[6]); nt.links.new(mx.outputs[2], bs.inputs["Base Color"])
    m.diffuse_color = (*cor_srgb(cor_hex), 1)
    return m

def trocar_folha(ob, nome_mat, cor_hex):
    for sl in ob.material_slots:
        if sl.material and any(k in sl.material.name.lower() for k in ("folha", "leaf", "leaves")):
            nova = folha_tingida(sl.material, nome_mat, cor_hex)
            sl.link = 'OBJECT'; sl.material = nova

SORTEIO_PALMEIRA_EXTRA = True
ARVORES_GLB = ["LIB_ArvoreGLB_1", "LIB_ArvoreGLB_2", "LIB_ArvoreGLB_3", "LIB_ArvoreGLB_4"]

def arvore(nome, p, col, tipo="verde", h=None, parent=None):
    """árvores de Elementos Cenario/Arvores (arvore_tree1/2.glb, teste_arvore_2/4.glb)."""
    if tipo == "jacaranda":
        ob = inst(nome, "LIB_ArvoreGLB_3", p, col, h=h or 9.0, parent=parent)
        trocar_folha(ob, "Folhas_jacaranda", "#b07ae8")
        return ob
    lib = rng.choice(ARVORES_GLB)
    return inst(nome, lib, p, col, h=h or rng.uniform(6.5, 9.5), parent=parent)

def planta_asset(nome, q, col, h, rot, flor, z, parent, n):
    """planta de canteiro = arbusto do 02_correcoes; metade com folhagem florida (rosa/vermelho/amarelo)."""
    ob = inst(nome, "LIB_Arbusto_A" if n % 2 == 0 else "LIB_Arbusto_B", q, col, h=h, rot=rot, parent=parent, z=z)
    if n % 2 == 0:
        cores = {"flor_rosa": "#f07ab0", "flor_verm": "#e85a4a", "flor_amar": "#f2c94a"}
        trocar_folha(ob, "Folhas_florida_" + flor[5:], cores[flor])
    return ob

def lib_palmeiras():
    """3 variantes de palmeira 3D (tronco anelado curvo + 11 folhas arqueadas com folíolos), 9 m, na Biblioteca_assets."""
    lib = colecao("Biblioteca_assets")
    for v in range(3):
        nome = f"LIB_Palmeira3D_{v + 1}"
        if bpy.data.objects.get(nome): continue
        r = random.Random(100 + v); m = Malha(); H = 9.0
        incl = r.uniform(0, 6.28); k_incl = (0.03, 0.07, 0.11)[v]; seg = 14; n = 8; pts = []
        for i in range(seg + 1):
            z = H * i / seg; d = k_incl * z * z / H
            pts.append(Vector((math.cos(incl) * d, math.sin(incl) * d, z)))
        for i in range(seg):
            r0 = 0.24 - 0.08 * i / seg; r1 = 0.24 - 0.08 * (i + 1) / seg
            anel = 1.06 if i % 2 == 0 else 1.0
            base = [(pts[i].x + r0 * anel * math.cos(2 * math.pi * j / n), pts[i].y + r0 * anel * math.sin(2 * math.pi * j / n), pts[i].z) for j in range(n)]
            topo = [(pts[i + 1].x + r1 * math.cos(2 * math.pi * j / n), pts[i + 1].y + r1 * math.sin(2 * math.pi * j / n), pts[i + 1].z) for j in range(n)]
            fc = [(j, (j + 1) % n, n + (j + 1) % n, n + j) for j in range(n)]
            if i == 0: fc.append(tuple(range(n))[::-1])
            m.add(base + topo, fc, M("tronco"))
        t = pts[-1]
        m.esfera((t.x, t.y, t.z + 0.1), 0.32, M("palma"), sub=1, esc=(1, 1, 1.3))
        for k in range(4):
            a = 2 * math.pi * k / 4; m.esfera((t.x + math.cos(a) * 0.3, t.y + math.sin(a) * 0.3, t.z - 0.15), 0.15, M("coco"), sub=1)
        nf = 11
        for k in range(nf):
            a = 2 * math.pi * k / nf + r.uniform(-0.15, 0.15); L = r.uniform(3.0, 3.8); ca, sa = math.cos(a), math.sin(a)
            subida = r.uniform(0.6, 1.4); queda = r.uniform(2.0, 3.0); segs = 8
            eixo = []
            for i in range(segs + 1):
                u = i / segs
                eixo.append(Vector((t.x + ca * u * L, t.y + sa * u * L, t.z + 0.2 + math.sin(u * 2.0) * subida - u * u * queda)))
            # raque fina
            for i in range(segs):
                p0, p1 = eixo[i], eixo[i + 1]
                m.add([(p0.x - sa * 0.04, p0.y + ca * 0.04, p0.z), (p0.x + sa * 0.04, p0.y - ca * 0.04, p0.z), (p1.x + sa * 0.03, p1.y - ca * 0.03, p1.z), (p1.x - sa * 0.03, p1.y + ca * 0.03, p1.z)], [(0, 1, 2, 3), (3, 2, 1, 0)], M("palma"))
            # folíolos em V (dois lados), pendendo
            for i in range(1, segs):
                u = i / segs; p0 = eixo[i]; w = 0.95 * math.sin(math.pi * min(1.0, u * 1.1))
                for sg in (-1, 1):
                    ponta = Vector((p0.x - sa * w * sg + ca * 0.25, p0.y + ca * w * sg + sa * 0.25, p0.z - 0.35 * w))
                    q0 = eixo[i - 1]; q1 = eixo[i + 1] if i + 1 <= segs else p0
                    vv = [tuple(q0), tuple(p0), tuple(ponta)]
                    m.add(vv, [(0, 1, 2), (2, 1, 0)], M("palma"))
        ob = m.objeto(nome, lib)
        LIB_H[nome] = H + 0.6
    for lc in bpy.context.view_layer.layer_collection.children:
        if lc.collection == lib: lc.exclude = True

def palmeira(nome, p, col, h=None, parent=None):
    """palmeira de Elementos Cenario/Arvores/palm_tree_png_realistic.glb."""
    if SORTEIO_PALMEIRA_EXTRA: rng.randint(1, 3)   # mantém a sequência do sorteio das versões já mostradas (cidade/lago)
    return inst(nome, "LIB_PalmeiraGLB", p, col, h=h or rng.uniform(6.5, 9.5), parent=parent)

def arbusto(nome, p, col, flores=True, parent=None, r=None):
    e = inst(nome, rng.choice(["LIB_Arbusto_A", "LIB_Arbusto_B"]), p, col, h=rng.uniform(1.0, 1.6), parent=parent)
    return e

def poste_rua(nome, p, yaw, col, caixa=False):
    return inst(nome, "LIB_Poste_rua_caixa" if caixa else "LIB_Poste_rua", p, col, rot=yaw)

# ------------------------------------------------------------------ alameda / barracas
CORES_LONA = [("branca", "#f3f0e8"), ("azul", "#2f7fe0"), ("amarela", "#f2c330"), ("turquesa", "#2fb8b0"), ("laranja", "#f08a2a"), ("ciano", "#39c0d8")]

def barraca(idx, t, v, cor, col):
    c = ax(t, v); e = empty(f"Barraca_{idx:02d}", (c.x, c.y, 0), col)
    ang = math.atan2(D.y, D.x)
    m = Malha(); ca, sa = math.cos(ang), math.sin(ang)
    def loc(u, w): return (c.x + u * ca - w * sa, c.y + u * sa + w * ca)
    L = 3.0; H = 3.1
    for u in (-L, L):
        for w in (-L, L):
            px, py = loc(u, w); m.caixa(px, py, 0.0, 0.2, 0.2, H, M("madeira"), rot=ang)
            m.caixa(px, py, 0.0, 0.5, 0.5, 0.12, M("concreto"), rot=ang)
    for u in (-L, L):
        px, py = loc(u, 0); m.caixa(px, py, H, 0.16, 2 * L + 0.2, 0.22, M("madeira"), rot=ang)
    for w in (-L, L):
        px, py = loc(0, w); m.caixa(px, py, H, 2 * L + 0.2, 0.16, 0.22, M("madeira"), rot=ang)
    m.objeto(f"Barraca_{idx:02d}_estrutura", col, pivo=(c.x, c.y, 0), parent=e)
    # cobertura piramidal com beiral
    m = Malha(); b = 3.5; z0 = H + 0.2; zt = z0 + 1.5
    base = [loc(-b, -b), loc(b, -b), loc(b, b), loc(-b, b)]
    verts = [(x, y, z0) for x, y in base] + [(c.x, c.y, zt)]
    faces = [(i, (i + 1) % 4, 4) for i in range(4)]
    m.add(verts, faces, mat_lona(cor[1], cor[0]))
    m.add(verts, [(4, (i + 1) % 4, i) for i in range(4)], mat_lona(cor[1], cor[0]))
    m.objeto(f"Barraca_{idx:02d}_cobertura", col, pivo=(c.x, c.y, 0), parent=e)
    for k, w in enumerate((-1.4, 1.4)):
        px, py = loc(0, w); mesa_bancos(f"Barraca_{idx:02d}_mesa_{k + 1}", Vector((px, py)), ang, col, e)
    return e

def etapa_alameda():
    limpar_colecao("Alameda"); col = colecao("Alameda")
    linha_ne = [(45, 11), (70, 11), (95, 11), (120, 11), (145, 11), (170, 11)]
    linha_so = [(57, -11), (82, -11), (107, -11), (132, -11), (157, -11)]
    cores = CORES_LONA
    idx = 1
    for k, (t, v) in enumerate(linha_ne + linha_so):
        barraca(idx, t, v, cores[(k * 2 + (0 if v > 0 else 1)) % len(cores)], col); idx += 1
    # bancos e canteiros no meio da alameda entre barracas, postes nas bordas
    ang = math.atan2(D.y, D.x)
    for k, t in enumerate((58, 108, 158)):
        c = ax(t, 0); canteiro(f"Canteiro_alameda_{k + 1}", c, 2.4, 1.3, col, ang=ang, n_arb=3)
        for w in (-3.2, 3.2):
            p = ax(t, w); banco(f"Banco_alameda_{k * 2 + (1 if w > 0 else 2)}", p, ang + (math.pi / 2 if w < 0 else -math.pi / 2), col)
    for k, t in enumerate((33, 83, 133, 183)):
        for w in (-3.2, 3.2):
            p = ax(t, w); banco(f"Banco_alameda_{10 + k * 2 + (1 if w > 0 else 2)}", p, ang + (math.pi / 2 if w < 0 else -math.pi / 2), col)
    n = 1
    for t in range(30, 205, 25):
        for v in (-19, 19):
            p = ax(t, v)
            if X0 + 2 < p.x < X1 - 2 and Y0 + 4 < p.y < Y1 - 2:
                poste(f"Poste_alameda_{n:02d}", p, col); n += 1
    print("alameda ok", idx - 1, "barracas")

# ------------------------------------------------------------------ palco
def etapa_palco():
    limpar_colecao("Palco"); col = colecao("Palco")
    e = empty("Palco", (PALCO.x, PALCO.y, 0), col)
    fd = math.atan2(D.y, D.x); c = PALCO
    H = 8 * ESPELHO            # 1,5 m de altura do deck = 8 degraus
    R = 11.0
    # deck circular de madeira (base de concreto até 0,2 abaixo do topo)
    m = Malha(); m.cilindro(c.x, c.y, 0.0, R, H - 0.06, M("concreto"), n=48)
    m.objeto("Palco_base", col, pivo=(c.x, c.y, 0), parent=e)
    m = Malha(); m.cilindro(c.x, c.y, H - 0.06, R, 0.06, M("madeira"), n=48)
    m.objeto("Palco_deck", col, pivo=(c.x, c.y, 0), parent=e)
    # parede de fundo em arco (metade NO), 2,2 m acima do deck
    m = Malha(); k = 24; ri, ro = R - 0.9, R - 0.3
    arc_o = [c + Vector((math.cos(fd + math.radians(100 + 160 * i / k)) * ro, math.sin(fd + math.radians(100 + 160 * i / k)) * ro)) for i in range(k + 1)]
    arc_i = [c + Vector((math.cos(fd + math.radians(100 + 160 * i / k)) * ri, math.sin(fd + math.radians(100 + 160 * i / k)) * ri)) for i in range(k + 1)]
    m.prisma(arc_o + arc_i[::-1], H, H + 2.2, M("pedra"))
    m.objeto("Palco_parede_fundo", col, pivo=(c.x, c.y, 0), parent=e)
    # arquibancada: 7 degraus semicirculares (espelho 0,1875, piso 0,9) descendo do deck para a praça
    m = Malha(); k = 36
    for s in range(1, 8):
        r0, r1 = R + 0.9 * (s - 1), R + 0.9 * s; zt = H - ESPELHO * s
        ao = [c + Vector((math.cos(fd + math.radians(-95 + 190 * i / k)) * r1, math.sin(fd + math.radians(-95 + 190 * i / k)) * r1)) for i in range(k + 1)]
        ai = [c + Vector((math.cos(fd + math.radians(-95 + 190 * i / k)) * r0, math.sin(fd + math.radians(-95 + 190 * i / k)) * r0)) for i in range(k + 1)]
        m.prisma(ao + ai[::-1], 0.0, zt, M("concreto"), m_topo=M("piso"))
    m.objeto("Arquibancada", col, pivo=(c.x, c.y, 0), parent=e)
    # escada central de uso (espelho 0,1875 / piso 0,27) embutida no eixo, 1,8 m de largura: 8 degraus
    m = Malha()
    for s in range(1, 9):
        zt = H - ESPELHO * s; r0 = R + PISO * (s - 1); r1 = R + PISO * s
        pts = [c + D * r0 + N * -0.9, c + D * r1 + N * -0.9, c + D * r1 + N * 0.9, c + D * r0 + N * 0.9]
        m.prisma(pts, zt - 0.02, zt + 0.02, M("pedra"))
    m.objeto("Palco_escada_central", col, pivo=(c.x, c.y, 0), parent=e)
    # rampa lateral sem degrau (lado NE do palco): 1:12, 18 m, 1,8 m de largura, com mureta
    m = Malha(); lado = N; ini = c + lado * (R + 0.9) + D * (-2.0)
    L = H * 12.0; w = 1.8
    a0 = ini + D * (-L / 2); a1 = ini + D * (L / 2)
    verts = [(*(a0 + lado * (-w / 2)), 0.0), (*(a0 + lado * (w / 2)), 0.0), (*(a1 + lado * (w / 2)), H), (*(a1 + lado * (-w / 2)), H),
             (*(a0 + lado * (-w / 2)), -0.3), (*(a0 + lado * (w / 2)), -0.3), (*(a1 + lado * (w / 2)), -0.3), (*(a1 + lado * (-w / 2)), -0.3)]
    # deck em declive: topo (0,1,2,3), laterais, base
    m.add(verts, [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], M("concreto"))
    # muretas da rampa (0,9 m acima do piso inclinado)
    for sgn in (-1, 1):
        q0 = a0 + lado * (sgn * (w / 2 + 0.1)); q1 = a1 + lado * (sgn * (w / 2 + 0.1))
        vv = [(*(q0 + lado * (-0.1)), 0.0), (*(q0 + lado * 0.1), 0.0), (*(q1 + lado * 0.1), H), (*(q1 + lado * (-0.1)), H),
              (*(q0 + lado * (-0.1)), 0.9), (*(q0 + lado * 0.1), 0.9), (*(q1 + lado * 0.1), H + 0.9), (*(q1 + lado * (-0.1)), H + 0.9)]
        m.add(vv, [(4, 5, 6, 7), (3, 2, 1, 0), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], M("pedra"))
    m.objeto("Palco_rampa", col, pivo=(c.x, c.y, 0), parent=e)
    # mastros e vela
    atras = [c + D * (-7.5) + N * (-8.0), c + D * (-7.5) + N * 8.0]
    frente = [c + D * 6.5 + N * (-9.0), c + D * 6.5 + N * 9.0]
    alt = {0: 10.5, 1: 5.0, 2: 5.0, 3: 9.0}   # vela em sela (paraboloide hiperbólico): pontas altas em diagonal
    m = Malha()
    for i, p in enumerate(atras + frente):
        m.cilindro(p.x, p.y, 0.0, 0.2, alt[i] + H * (1 if i < 2 else 0) * 0 + H, M("metal"), n=10, r1=0.14)
    m.objeto("Palco_mastros", col, pivo=(c.x, c.y, 0), parent=e)
    m = Malha(); g = 14
    P00 = Vector((*atras[0], H + alt[0] - 0.3)); P01 = Vector((*atras[1], H + alt[1] - 0.3))
    P10 = Vector((*frente[0], H + alt[2] - 0.3)); P11 = Vector((*frente[1], H + alt[3] - 0.3))
    verts = []
    for i in range(g + 1):
        u = i / g
        for j in range(g + 1):
            v = j / g
            p = (P00 * (1 - u) * (1 - v) + P01 * (1 - u) * v + P10 * u * (1 - v) + P11 * u * v)
            p.z -= 0.6 * math.sin(math.pi * u) * math.sin(math.pi * v)
            verts.append(tuple(p))
    faces = [(i * (g + 1) + j, (i + 1) * (g + 1) + j, (i + 1) * (g + 1) + j + 1, i * (g + 1) + j + 1) for i in range(g) for j in range(g)]
    m.add(verts, faces, M("lona")); m.add(verts, [tuple(reversed(f)) for f in faces], M("lona"))
    m.objeto("Palco_vela", col, pivo=(c.x, c.y, 0), parent=e)
    # postes e bancos na praça do palco
    for k in range(5):
        a = fd + math.radians(-80 + 40 * k); p = c + Vector((math.cos(a) * 24, math.sin(a) * 24))
        if X0 + 2 < p.x < X1 - 2 and Y0 + 2 < p.y < Y1 - 2:
            poste(f"Poste_palco_{k + 1}", p, col)
        a = fd + math.radians(-60 + 40 * k); p = c + Vector((math.cos(a) * 22, math.sin(a) * 22))
        if X0 + 2 < p.x < X1 - 2 and Y0 + 2 < p.y < Y1 - 2:
            banco(f"Banco_palco_{k + 1}", p, a + math.pi, col)
    print("palco ok")

def lade(v, k):
    return v * k

# ------------------------------------------------------------------ bosque
def livre(p, P, extra=()):
    if not (X0 + 3 < p.x < X1 - 3 and Y0 + 3 < p.y < Y1 - 3): return False
    if dentro(p, P["campo"]) or dist_poly(p, P["campo"]) < 9.5: return False
    if dentro(p, P["alameda"]) or dist_poly(p, P["alameda"]) < 2.5: return False
    if dentro(p, P["lago"]) or dist_poly(p, P["lago"]) < 4.5: return False
    if (p - PALCO).length < 29: return False
    if dist_poly(p, P["bosque_loop"]) < 3.0: return False
    for nome, pts in P["lig"].items():
        if dist_polilinha(p, pts) < 2.8: return False
    for q, r in extra:
        if (p - q).length < r: return False
    return True

def etapa_bosque():
    limpar_colecao("Bosque"); col = colecao("Bosque"); P = pl()
    postos = []
    n_arv = n_pal = n_jac = 0
    # jacarandás (3) em pontos fixos conforme a vista de cima
    for q in [Vector((-118, 42)), Vector((-82, -8)), Vector((-125, -48))]:
        if livre(q, P): arvore(f"Jacaranda_{n_jac + 1}", q, col, tipo="jacaranda", h=8.5); postos.append((q, 7.0)); n_jac += 1
    # bosque denso: região SO da alameda (x < 20, y < 60) + faixa em volta do contorno
    tent = 0
    while n_arv + n_pal < 330 and tent < 20000:
        tent += 1
        p = Vector((rng.uniform(X0 + 4, 30), rng.uniform(Y0 + 4, Y1 - 4)))
        if not livre(p, P, postos): continue
        if p.x > -5 and p.y > 20: continue
        if rng.random() < 0.3:
            palmeira(f"Palmeira_bosque_{n_pal + 1:03d}", p, col); n_pal += 1; postos.append((p, 3.2))
        else:
            arvore(f"Arvore_bosque_{n_arv + 1:03d}", p, col, h=rng.uniform(7.5, 10.5)); n_arv += 1; postos.append((p, 4.6))
    # fileira de palmeiras e postes em volta do contorno do campo (lado externo, a 2,5 m do caminho)
    cont = offset_poly(P["campo"], 8.5); k = 0; acum = 0.0; np_ = 0
    pts = cont + [cont[0]]
    per = sum((pts[i + 1] - pts[i]).length for i in range(len(pts) - 1))
    passo = per / 46
    prox = passo / 2; dist = 0.0; i_ = 0
    for i in range(len(pts) - 1):
        a, b = pts[i], pts[i + 1]; L = (b - a).length
        while prox <= dist + L:
            q = a + (b - a) * ((prox - dist) / L)
            if X0 + 3 < q.x < X1 - 3 and Y0 + 3 < q.y < Y1 - 3 and dist_poly(q, P["alameda"]) > 2.0 and dist_poly(q, P["lago"]) > 4 and (q - PALCO).length > 28:
                if i_ % 2 == 0:
                    poste(f"Poste_contorno_{np_ + 1:02d}", q, col); np_ += 1
                else:
                    palmeira(f"Palmeira_contorno_{k + 1:02d}", q, col); k += 1
                postos.append((q, 3.0))
            i_ += 1; prox += passo
        dist += L
    # bancos nos recuos da trilha do bosque (a 2,6 m do eixo, virados para a trilha)
    loop = P["bosque_loop"]; nb = 0
    for i in range(0, len(loop), 9):
        a, b = loop[i], loop[(i + 1) % len(loop)]; t = (b - a).normalized(); nn = Vector((-t.y, t.x))
        q = loop[i] + nn * 2.8
        if livre(q, P, []) or dist_poly(q, P["bosque_loop"]) > 2.2:
            if X0 + 3 < q.x < X1 - 3 and Y0 + 3 < q.y < Y1 - 3 and not dentro(q, P["alameda"]):
                banco(f"Banco_bosque_{nb + 1:02d}", q, math.atan2(-nn.y, -nn.x), col); nb += 1
                postos.append((q, 2.0))
    # postes na trilha (lado interno), a cada ~28 m
    npb = 0
    for i in range(4, len(loop), 14):
        a, b = loop[i], loop[(i + 1) % len(loop)]; t = (b - a).normalized(); nn = Vector((-t.y, t.x))
        q = loop[i] - nn * 2.6
        if X0 + 3 < q.x < X1 - 3 and Y0 + 3 < q.y < Y1 - 3 and not dentro(q, P["alameda"]):
            poste(f"Poste_bosque_{npb + 1:02d}", q, col); npb += 1
    # canteiros floridos no bosque
    nc = 0
    for q in [Vector((-105, -5)), Vector((-60, -50)), Vector((-135, 20)), Vector((-45, 35)), Vector((-20, -75))]:
        if livre(q, P, []):
            canteiro(f"Canteiro_bosque_{nc + 1}", q, 3.0, 2.0, col, ang=rng.uniform(0, 3), n_arb=4); nc += 1
    # arbustos soltos
    na = 0; tent = 0
    while na < 120 and tent < 8000:
        tent += 1
        p = Vector((rng.uniform(X0 + 4, 20), rng.uniform(Y0 + 4, Y1 - 4)))
        if p.x > -5 and p.y > 20: continue
        if livre(p, P, [(q, r * 0.5) for q, r in postos]):
            arbusto(f"Arbusto_bosque_{na + 1:02d}", p, col, flores=rng.random() < 0.5); na += 1
    print("bosque ok", n_arv, "arvores", n_pal, "palmeiras", n_jac, "jacarandas", k, "palmeiras contorno", np_, "postes contorno", nb, "bancos", nc, "canteiros", na, "arbustos")

# ------------------------------------------------------------------ lago e pavilhão
def etapa_lago():
    limpar_colecao("Lago"); limpar_colecao("Pavilhao"); col = colecao("Lago"); P = pl(); lago = P["lago"]
    e = empty("Lago", (98, -78, 0), col)
    # fundo (−1,0 m) com paredes, água a −0,3, mureta de pedra 1 m de largura e 0,35 m de altura
    m = Malha(); m.prisma(lago, -1.0, -0.98, M("fundo"))
    fech = lambda L: L + [L[0]]
    m.faixa(fech(lago), fech(lago), -0.98, M("fundo"))
    m.objeto("Lago_fundo", col, pivo=(98, -78, 0), parent=e)
    m = Malha()
    k = len(lago); verts = [(p.x, p.y, -1.0) for p in lago] + [(p.x, p.y, 0.0) for p in lago]
    faces = [((i + 1) % k, i, k + i, k + (i + 1) % k) for i in range(k)]
    m.add(verts, faces, M("rocha")); m.objeto("Lago_parede", col, pivo=(98, -78, 0), parent=e)
    m = Malha(); m.prisma(lago, -0.32, -0.3, M("agua"), tampa_baixo=False, lados=False)
    m.objeto("Lago_agua", col, pivo=(98, -78, 0), parent=e)
    m = Malha(); m.faixa(fech(lago), fech(offset_poly(lago, 1.0)), 0.35, M("pedra"), z_lado=-0.05, m_lado=M("rocha"))
    m.objeto("Lago_mureta", col, pivo=(98, -78, 0), parent=e)
    # ilha com rochas e plantas
    ci = Vector((104, -78)); m = Malha()
    m.cilindro(ci.x, ci.y, -1.0, 4.2, 0.9, M("terra"), n=16, r1=3.4)
    m.objeto("Lago_ilha", col, pivo=(ci.x, ci.y, 0), parent=e)
    nr = 0
    for kk in range(9):
        a = 2 * math.pi * kk / 9; q = ci + Vector((math.cos(a) * 3.3, math.sin(a) * 3.3))
        m = Malha(); r = rng.uniform(0.55, 0.9)
        m.esfera((q.x, q.y, -0.3 + r * 0.3), r, M("rocha"), sub=1, esc=(1.3, 1.0, 0.7)); m.objeto(f"Lago_rocha_{nr + 1:02d}", col, pivo=(q.x, q.y, 0), parent=e); nr += 1
    for kk in range(4):
        a = rng.uniform(0, 6.28); q = ci + Vector((math.cos(a) * 1.2, math.sin(a) * 1.2))
        r = rng.uniform(0.6, 0.9)
        fl = rng.choice(["flor_rosa", "flor_amar"])
        rot = 0.0
        for j in range(4):
            aa = rng.uniform(0, 6.28); rot += aa
        planta_asset(f"Lago_ilha_planta_{kk + 1}", q, col, h=1.0 + r, rot=rot, flor=fl, z=-0.1, parent=e, n=kk)
    # rochas na margem (fora da mureta) e canteiros em volta do lago
    for kk in range(10):
        i = int(len(lago) * kk / 10); p = lago[i]; q = offset_poly(lago, 1.6)[i]
        m = Malha(); r = rng.uniform(0.5, 0.8)
        m.esfera((q.x, q.y, r * 0.45), r, M("rocha"), sub=1, esc=(1.4, 1.0, 0.7)); m.objeto(f"Lago_rocha_{nr + 1:02d}", col, pivo=(q.x, q.y, 0), parent=e); nr += 1
    off = offset_poly(lago, 6.5); nc = 0; npl = 0; npo = 0
    for kk in range(8):
        i = int(len(off) * kk / 8); q = off[i]
        if not (X0 + 3 < q.x < X1 - 3 and Y0 + 3 < q.y < Y1 - 3) or dist_poly(q, P["campo"]) < 8 or (q.x > 124 and -80 < q.y < -62): continue
        if kk % 2 == 0:
            canteiro(f"Canteiro_lago_{nc + 1}", q, 2.6, 1.8, col, ang=rng.uniform(0, 3), n_arb=4); nc += 1
        else:
            palmeira(f"Palmeira_lago_{npl + 1}", q, col, h=rng.uniform(5.5, 7.5)); npl += 1
    off2 = offset_poly(lago, 4.5)
    for kk in range(5):
        i = int(len(off2) * (kk + 0.5) / 5); q = off2[i]
        if X0 + 3 < q.x < X1 - 3 and Y0 + 3 < q.y < Y1 - 3 and dist_poly(q, P["campo"]) > 8 and not (q.x > 124 and -80 < q.y < -62):
            poste(f"Poste_lago_{npo + 1}", q, col); npo += 1
    for kk in range(3):
        i = int(len(off2) * (kk + 0.25) / 3); q = off2[i]
        if X0 + 3 < q.x < X1 - 3 and Y0 + 3 < q.y < Y1 - 3 and dist_poly(q, P["campo"]) > 8 and not (q.x > 124 and -80 < q.y < -62):
            dirv = (Vector((98, -78)) - q); banco(f"Banco_lago_{kk + 1}", q, math.atan2(dirv.y, dirv.x), col)
    # pavilhão de apoio (térreo 14 x 9 x 3,6, laje com platibanda, 3 portas e 2 janelas)
    cp = colecao("Pavilhao"); cx, cy = 134.0, -72.0; sx, sy, h = 14.0, 9.0, 3.6
    e2 = empty("Pavilhao_apoio", (cx, cy, 0), cp)
    m = Malha(); m.caixa(cx, cy, 0.0, sx, sy, h, M("parede"))
    m.objeto("Pavilhao_corpo", cp, pivo=(cx, cy, 0), parent=e2)
    m = Malha(); m.caixa(cx, cy, h, sx + 0.3, sy + 0.3, 0.3, M("laje"))
    platibanda(m, cx - sx / 2, cx + sx / 2, cy - sy / 2, cy + sy / 2, h + 0.3, h + 0.8, M("parede"), vao=("E", cy - 2.0, 0.45))
    lj = m.objeto("Pavilhao_laje", cp, pivo=(cx, cy, h), parent=e2)
    ESCADAS_MAO[:] = [e for e in ESCADAS_MAO if e["predio"] != "Pavilhao_apoio"]
    escada_mao("Pavilhao_EscadaMao", (cx + sx / 2, cy - 2.0), (1, 0), h + 0.3, Z_PISO, cp, "Pavilhao_apoio", parent=e2)
    gravar_escadas_json()
    # portas na face oeste (virada para o lago): 1,21 x 2,27 (referência), 2 amarelas + 1 cinza; janelas 1,2 x 1,15 nas faces N e S
    xf = cx - sx / 2 - 0.03
    for k, (dy, mm) in enumerate(((-2.8, "porta_amar"), (0.0, "porta_amar"), (2.8, "porta_cinza"))):
        m = Malha(); m.caixa(xf, cy + dy, 0.0, 0.06, 1.21, 2.27, M(mm))
        m.caixa(xf, cy + dy, 2.27, 0.1, 1.45, 0.12, M("laje"))
        m.objeto(f"Pavilhao_porta_{k + 1}", cp, pivo=(xf, cy + dy, 0), parent=e2)
    for k, (dx, yy) in enumerate(((-3.5, cy - sy / 2 - 0.03), (3.5, cy - sy / 2 - 0.03), (-3.5, cy + sy / 2 + 0.03), (3.5, cy + sy / 2 + 0.03))):
        m = Malha(); m.caixa(cx + dx, yy, 1.3, 1.2, 0.06, 1.15, M("vidro")); m.caixa(cx + dx, yy, 1.3 - 0.05, 1.3, 0.08, 0.05, M("laje"))
        m.objeto(f"Pavilhao_janela_{k + 1}", cp, pivo=(cx + dx, yy, 0), parent=e2)
    m = Malha(); m.caixa(cx + 2, cy + 1, h + 0.3, 1.2, 1.2, 0.8, M("laje")); m.objeto("Pavilhao_casa_maquinas", cp, pivo=(cx + 2, cy + 1, h), parent=e2)
    # piso do pavilhão (calçada em volta)
    m = Malha(); m.prisma([(cx - sx / 2 - 2, cy - sy / 2 - 2), (cx + sx / 2 + 2, cy - sy / 2 - 2), (cx + sx / 2 + 2, cy + sy / 2 + 2), (cx - sx / 2 - 2, cy + sy / 2 + 2)], -0.05, Z_PISO, M("piso"))
    m.objeto("Pavilhao_piso", cp, pivo=(cx, cy, 0), parent=e2)
    print("lago ok", nr, "rochas", nc, "canteiros", npl, "palmeiras")

# ------------------------------------------------------------------ perímetro: cerca, portões
def etapa_perimetro():
    limpar_colecao("Perimetro"); col = colecao("Perimetro")
    # percurso da cerca (anti-horário a partir do canto SO), vãos dos portões
    vaos = []
    for nome, (px, py), lado, larg in PORTOES:
        vaos.append((lado, (px if lado in "NS" else py), larg))
    def aberto(lado, s):
        for l, c, w in vaos:
            if l == lado and abs(s - c) < w / 2 + 0.6: return True
        return False
    lados = [("S", Vector((X0, Y0)), Vector((1, 0)), X1 - X0), ("E", Vector((X1, Y0)), Vector((0, 1)), Y1 - Y0),
             ("N", Vector((X1, Y1)), Vector((-1, 0)), X1 - X0), ("W", Vector((X0, Y1)), Vector((0, -1)), Y1 - Y0)]
    npil = ngr = 0; vao = 6.0
    for lado, ini, dirv, L in lados:
        n = int(round(L / vao)); passo = L / n
        for i in range(n + 1):
            p = ini + dirv * (passo * i)
            s = p.x if lado in "NS" else p.y
            if aberto(lado, s) and not any(abs(s - c) <= w / 2 + 0.6 and abs(s - c) >= w / 2 - 0.6 for l, c, w in vaos if l == lado):
                continue
            if i == n and lado != "W": continue  # canto é o primeiro do próximo lado
            m = Malha(); m.caixa(p.x, p.y, 0.0, 0.5, 0.5, 1.9, M("pilar")); m.caixa(p.x, p.y, 1.9, 0.62, 0.62, 0.14, M("pedra")); m.caixa(p.x, p.y, 2.04, 0.3, 0.3, 0.12, M("pedra"))
            m.objeto(f"Cerca_pilar_{npil + 1:03d}", col, pivo=(p.x, p.y, 0)).location.z += DZ_CERCA_SEM_ANEL; npil += 1   # item 04
        for i in range(n):
            a = ini + dirv * (passo * i); b = ini + dirv * (passo * (i + 1)); mid = (a + b) / 2
            s = mid.x if lado in "NS" else mid.y
            if aberto(lado, s): continue
            m = Malha(); ang = math.atan2(dirv.y, dirv.x); comp = passo - 0.5
            m.caixa(mid.x, mid.y, 1.25, comp, 0.05, 0.05, M("metal"), rot=ang)
            m.caixa(mid.x, mid.y, 0.3, comp, 0.05, 0.05, M("metal"), rot=ang)
            nb = int(comp / 0.15)
            for k in range(nb):
                q = a + dirv * (0.25 + 0.075 + k * (comp / nb))
                m.caixa(q.x, q.y, 0.1, 0.03, 0.03, 1.25, M("metal"), rot=ang)
            m.objeto(f"Cerca_grade_{ngr + 1:03d}", col, pivo=(mid.x, mid.y, 0)).location.z += DZ_CERCA_SEM_ANEL; ngr += 1   # item 04
    # portões: 2 pilares grandes com lanterna + folhas abertas (giradas 90°) + piso de entrada
    for nome, (px, py), lado, larg in PORTOES:
        c = Vector((px, py)); e = empty(nome, (px, py, 0), col)
        t = Vector((1, 0)) if lado in "NS" else Vector((0, 1))
        dentro_ = Vector((0, 1)) if lado == "S" else Vector((0, -1)) if lado == "N" else Vector((1, 0)) if lado == "W" else Vector((-1, 0))
        for sgn, k in ((-1, 1), (1, 2)):
            p = c + t * (sgn * (larg / 2 + 0.5))
            m = Malha(); m.caixa(p.x, p.y, 0.0, 0.9, 0.9, 2.7, M("pilar")); m.caixa(p.x, p.y, 2.7, 1.05, 1.05, 0.18, M("pedra"))
            m.caixa(p.x, p.y, 2.88, 0.3, 0.3, 0.5, M("lampada")); m.caixa(p.x, p.y, 3.38, 0.4, 0.4, 0.1, M("metal"))
            m.objeto(f"{nome}_pilar_{k}", col, pivo=(p.x, p.y, 0), parent=e).location.z += DZ_CERCA_SEM_ANEL   # item 04
            # folha aberta para dentro, encostada no pilar
            m = Malha(); q0 = p + t * (-sgn * 0.5); folha = larg / 2 - 0.1
            ang = math.atan2(dentro_.y, dentro_.x); mid = q0 + dentro_ * (folha / 2)
            m.caixa(mid.x, mid.y, 1.9, folha, 0.05, 0.06, M("metal"), rot=ang); m.caixa(mid.x, mid.y, 0.3, folha, 0.05, 0.06, M("metal"), rot=ang)
            for j in range(int(folha / 0.15)):
                q = q0 + dentro_ * (0.1 + j * 0.15); m.caixa(q.x, q.y, 0.1, 0.03, 0.03, 1.95, M("metal"), rot=ang)
            m.objeto(f"{nome}_folha_{k}", col, pivo=(q0.x, q0.y, 0), parent=e)
        m = Malha(); a = c + t * (-larg / 2 - 1.0) + dentro_ * (-CALC); b = c + t * (larg / 2 + 1.0) + dentro_ * 6.0
        m.prisma([(min(a.x, b.x), min(a.y, b.y)), (max(a.x, b.x), min(a.y, b.y)), (max(a.x, b.x), max(a.y, b.y)), (min(a.x, b.x), max(a.y, b.y))], -0.05, Z_PISO, M("piso"))
        m.objeto(f"{nome}_piso", col, pivo=(px, py, 0), parent=e)
    print("perimetro ok", npil, "pilares", ngr, "grades", len(PORTOES), "portoes")


# ------------------------------------------------------------------ escadas de agarrar (padrão aprovado, tools/escadas_mao_blender.py)
# vergalhão pintado preso na parede, termina RENTE à laje; laterais r 2 cm a ±0,22 m; degraus r 1,5 cm a cada 0,25 m
# contados da laje para baixo; degraus a 0,18 m da parede; mãos-francesas a cada ~1,5 m; sapatas no chão.
PASSO_MAO, AFASTA_MAO, MEIA_MAO = 0.25, 0.18, 0.22
ESCADAS_MAO = []

def tubo(m, a, b, r, mm, lados=8):
    a, b = Vector(a), Vector(b); d = b - a
    if d.length < 1e-4: return
    z = d.normalized(); x = z.orthogonal().normalized(); y = z.cross(x)
    vs = [a + (x * math.cos(2 * math.pi * i / lados) + y * math.sin(2 * math.pi * i / lados)) * r for i in range(lados)]
    vs += [v + d for v in vs]
    fc = [(i, (i + 1) % lados, lados + (i + 1) % lados, lados + i) for i in range(lados)]
    fc += [tuple(range(lados))[::-1], tuple(range(lados, 2 * lados))]
    m.add([tuple(v) for v in vs], fc, mm)

def escada_mao(nome, pe, n, topo, chao, col, predio, parent=None):
    """pe = ponto na face da parede (2D), n = normal para fora (2D)."""
    mf = mat_ferro_escada()
    n = Vector(n).normalized(); t = Vector((-n.y, n.x)); pe = Vector(pe)
    plano = pe + n * AFASTA_MAO
    m = Malha()
    degraus = int((topo - chao) / PASSO_MAO) - 1
    for sg in (-1, 1):
        b = plano + t * (sg * MEIA_MAO)
        tubo(m, (b.x, b.y, chao), (b.x, b.y, topo), 0.02, mf)
        m.caixa(b.x, b.y, chao, 0.12, 0.12, 0.02, mf)                       # sapata
        zz = chao + 0.75
        while zz < topo - 0.3:                                             # mão-francesa até a parede
            w = pe + t * (sg * MEIA_MAO)
            tubo(m, (b.x, b.y, zz), (w.x, w.y, zz), 0.012, mf)
            m.caixa(w.x - n.x * 0.005, w.y - n.y * 0.005, zz - 0.06, 0.08 if abs(n.x) < 0.5 else 0.01, 0.01 if abs(n.x) < 0.5 else 0.08, 0.12, mf)
            zz += 1.5
    for k in range(1, degraus + 1):
        zz = topo - PASSO_MAO * k
        a = plano + t * (-MEIA_MAO); b = plano + t * MEIA_MAO
        tubo(m, (a.x, a.y, zz), (b.x, b.y, zz), 0.015, mf)
    ob = m.objeto(nome, col, pivo=(plano.x, plano.y, chao), parent=parent)
    ESCADAS_MAO.append(dict(id=5000 + len(ESCADAS_MAO) + 1, predio=predio, px=round(pe.x, 4), pz=round(pe.y, 4), nx=round(n.x, 4), nz=round(n.y, 4),
                            topo=round(topo, 4), chao=round(chao, 4), degraus=degraus, passo=PASSO_MAO, afasta=AFASTA_MAO, meia_largura=MEIA_MAO, mureta=""))
    return ob

def mat_ferro_escada():
    return mat("tri_metal_pintado_2a2d31_1_1_n", cor_srgb("#2a2d31"), rough=0.5, metal=0.6)

def platibanda(m, x0, x1, y0, y1, z0, z1, mm, vao=None, fora=0.15, dentro=0.1):
    """4 muretas; vao = (face 'S'|'N'|'W'|'E', centro, meia_largura) abre passagem para a escada."""
    paredes = {"S": ("x", x0 - fora, x1 + fora, y0 - fora, y0 + dentro), "N": ("x", x0 - fora, x1 + fora, y1 - dentro, y1 + fora),
               "W": ("y", y0 + dentro, y1 - dentro, x0 - fora, x0 + dentro), "E": ("y", y0 + dentro, y1 - dentro, x1 - dentro, x1 + fora)}
    for f, (eixo, a, b, c0, c1) in paredes.items():
        trechos = [(a, b)]
        vaos = [vao] if vao and isinstance(vao[0], str) else (vao or [])
        for vf, vc, vm in sorted([v for v in vaos if v[0] == f], key=lambda v: v[1]):
            ultimo = trechos.pop(); trechos += [(ultimo[0], vc - vm), (vc + vm, ultimo[1])]
        for ta, tb in trechos:
            if tb - ta < 0.05: continue
            if eixo == "x": m.prisma([(ta, c0), (tb, c0), (tb, c1), (ta, c1)], z0, z1, mm)
            else: m.prisma([(c0, ta), (c1, ta), (c1, tb), (c0, tb)], z0, z1, mm)

def gravar_escadas_json(refeitos=("",)):
    """junta com o arquivo existente: troca só as escadas dos prédios refeitos nesta etapa."""
    caminho = os.path.join(os.path.dirname(os.path.abspath(__file__)), "escadas_mao_parque.json")
    velhos = []
    if os.path.exists(caminho):
        velhos = json.load(open(caminho, encoding="utf-8")).get("escadas", [])
    novos = {e["predio"] for e in ESCADAS_MAO}
    todas = [e for e in velhos if e["predio"] not in novos and not any(e["predio"].startswith(r) for r in refeitos if r)] + ESCADAS_MAO
    todas.sort(key=lambda e: e["predio"])
    for i, e in enumerate(todas): e["id"] = 5001 + i
    json.dump({"escadas": todas, "coordenadas": "Unity (x = X Blender, z = Y Blender, y = Z Blender)"}, open(caminho, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    return caminho

# ------------------------------------------------------------------ cidade de borda
CORES_PREDIO = ["#e8836b", "#f2c14e", "#9cc9e6", "#f0a35a", "#f3e7d3", "#e9a3a0", "#b8d08d", "#f6d5a3", "#d98a7a", "#bfd9ea"]

def predio(nome, x0, x1, y0, y1, andares, cor, col, frente):
    """caixa com janelas (quads 2 cm à frente da parede), porta na face `frente` ('N','S','E','W'), laje com platibanda."""
    m = Malha(); h = andares * 3.2; cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    mp = mat("Predio_" + cor.strip("#"), cor_srgb(cor))
    m.caixa(cx, cy, 0.0, x1 - x0, y1 - y0, h, mp)
    m.caixa(cx, cy, h, x1 - x0 + 0.3, y1 - y0 + 0.3, 0.25, M("laje"))
    # escada de agarrar nos fundos (face oposta à porta), no vão entre duas colunas de janelas
    fundo = {"N": "S", "S": "N", "E": "W", "W": "E"}[frente]
    a_, b_ = (x0, x1) if fundo in "NS" else (y0, y1)
    comp = b_ - a_; nj = max(1, int(comp // 3.2)); passo_j = comp / nj
    s_esc = a_ + passo_j * (nj // 2) if nj >= 2 else a_ + 0.6
    vaos = [(fundo, s_esc, 0.45)]
    s_fr = None
    if andares >= 3:   # prédio alto: escada também na fachada da rua, longe da porta (que fica na coluna do meio)
        af, bf = (x0, x1) if frente in "NS" else (y0, y1)
        cf = bf - af; njf = max(1, int(cf // 3.2)); pf = cf / njf
        s_fr = af + pf * 1 if njf >= 2 else af + 0.6
        if njf >= 2 and abs(s_fr - (af + pf * (njf // 2 + 0.5))) < 1.3: s_fr = af + 0.6
        vaos.append((frente, s_fr, 0.45))
    platibanda(m, x0, x1, y0, y1, h + 0.25, h + 0.9, mp, vao=vaos)
    # janelas em cada face
    faces = [("S", y0 - 0.02, x0, x1, True), ("N", y1 + 0.02, x0, x1, True), ("W", x0 - 0.02, y0, y1, False), ("E", x1 + 0.02, y0, y1, False)]
    for f, pos, a, b, horiz in faces:
        comp = b - a; nj = max(1, int(comp // 3.2)); passo = comp / nj
        for k in range(andares):
            zb = k * 3.2 + 1.0
            for j in range(nj):
                s = a + passo * (j + 0.5)
                if k == 0 and f == frente and j == nj // 2:
                    if horiz: m.caixa(s, pos, 0.0, 1.21, 0.04, 2.27, M("porta_cinza")); m.caixa(s, pos, 2.27, 1.8, 0.5, 0.1, M("laje"))
                    else: m.caixa(pos, s, 0.0, 0.04, 1.21, 2.27, M("porta_cinza")); m.caixa(pos, s, 2.27, 0.5, 1.8, 0.1, M("laje"))
                    continue
                if horiz:
                    m.caixa(s, pos, zb, 1.2, 0.04, 1.15, M("vidro")); m.caixa(s, pos, zb - 0.06, 1.4, 0.08, 0.06, M("laje"))
                else:
                    m.caixa(pos, s, zb, 0.04, 1.2, 1.15, M("vidro")); m.caixa(pos, s, zb - 0.06, 0.08, 1.4, 0.06, M("laje"))
    ob = m.objeto(nome, col, pivo=(cx, cy, 0))
    ob.location.z += DZ_PREDIO_SEM_PISO   # item 04 (02/12): sem a faixa de piso, o prédio assenta na grama (y −0,08)
    pe = {"S": (s_esc, y0), "N": (s_esc, y1), "W": (x0, s_esc), "E": (x1, s_esc)}[fundo]
    nn = {"S": (0, -1), "N": (0, 1), "W": (-1, 0), "E": (1, 0)}[fundo]
    escada_mao(nome + "_EscadaMao", pe, nn, h + 0.25, Z_CALC - 0.02, col, nome, parent=ob)
    if s_fr is not None:
        pe = {"S": (s_fr, y0), "N": (s_fr, y1), "W": (x0, s_fr), "E": (x1, s_fr)}[frente]
        nn = {"S": (0, -1), "N": (0, 1), "W": (-1, 0), "E": (1, 0)}[frente]
        escada_mao(nome + "_EscadaMao_frente", pe, nn, h + 0.25, Z_CALC - 0.02, col, nome + "_frente", parent=ob)
    return ob

def etapa_cidade():
    limpar_colecao("Cidade_borda"); col = colecao("Cidade_borda")
    ESCADAS_MAO[:] = [e for e in ESCADAS_MAO if not e["predio"].startswith("Predio_")]
    ex0, ex1 = X0 - 2 * CALC - RUA, X1 + 2 * CALC + RUA; ey0, ey1 = Y0 - 2 * CALC - RUA, Y1 + 2 * CALC + RUA
    # lotes ao longo de cada lado, pulando as ruas de saída (14 m + 3 m calçada de cada lado)
    def bloqueado(lado, s):
        for l, pos in RUAS_SAIDA:
            if l == lado and abs(s - pos) < RUA / 2 + CALC + 0.5: return True
        return False
    npr = 0; narv = 0
    bandas = [("S", ey0, ex0, ex1), ("N", ey1, ex0, ex1), ("W", ex0, ey0, ey1), ("E", ex1, ey0, ey1)]
    for lado, borda, a, b in bandas:
        s = a + 1.0
        while s < b - 8:
            larg = rng.uniform(11, 20); prof = rng.uniform(14, PREDIOS - 2)
            if s + larg > b - 1: larg = b - 1 - s
            if larg < 7: break
            if bloqueado(lado, s) or bloqueado(lado, s + larg):
                s += 2.0; continue
            andares = rng.choice([2, 3, 3, 4, 4, 5]); cor = rng.choice(CORES_PREDIO)
            if lado == "S": x0, x1, y0, y1 = s, s + larg, borda - prof, borda
            elif lado == "N": x0, x1, y0, y1 = s, s + larg, borda, borda + prof
            elif lado == "W": x0, x1, y0, y1 = borda - prof, borda, s, s + larg
            else: x0, x1, y0, y1 = borda, borda + prof, s, s + larg
            frente = {"S": "N", "N": "S", "W": "E", "E": "W"}[lado]
            predio(f"Predio_{npr + 1:03d}", x0, x1, y0, y1, andares, cor, col, frente); npr += 1
            s += larg + rng.uniform(0.8, 2.5)
        # árvores de rua na calçada externa (a 1,2 m do meio-fio), a cada ~12 m
        s = a + 6
        while s < b - 4:
            if not bloqueado(lado, s) and abs(((s - a - 15) % 30) - 15) < 12:
                if lado == "S": q = Vector((s, ey0 + CALC - 1.0))
                elif lado == "N": q = Vector((s, ey1 - CALC + 1.0))
                elif lado == "W": q = Vector((ex0 + CALC - 1.0, s))
                else: q = Vector((ex1 - CALC + 1.0, s))
                if rng.random() < 0.6: palmeira(f"Palmeira_rua_{narv + 1:03d}", q, col, h=rng.uniform(5.5, 8))
                else: arvore(f"Arvore_rua_{narv + 1:03d}", q, col, h=rng.uniform(5.5, 7))
                narv += 1
            s += rng.uniform(10, 14)

    # postes de rua (brazilian_streetlight do 02_correcoes), calçada externa a 0,6 m do meio-fio, a cada ~30 m, braço sobre a rua
    npr_ = 0
    for lado, borda, a, b in bandas:
        s = a + 15
        while s < b - 10:
            if not bloqueado(lado, s):
                if lado == "S": q = Vector((s, ey0 + CALC - 0.6)); yaw = math.pi / 2
                elif lado == "N": q = Vector((s, ey1 - CALC + 0.6)); yaw = -math.pi / 2
                elif lado == "W": q = Vector((ex0 + CALC - 0.6, s)); yaw = 0.0
                else: q = Vector((ex1 - CALC + 0.6, s)); yaw = math.pi
                poste_rua(f"Poste_rua_{npr_ + 1:03d}", q, yaw, col, caixa=(npr_ % 6 == 5)); npr_ += 1
            s += 30
    print("postes de rua", npr_)
    # 02/12/2026 item 04: o "Piso_quarteiroes" (piso da faixa dos prédios) era a faixa azul que o Eduardo mandou tirar do
    # mapa. APAGADO da cena; não é mais criado aqui. Não recriar.
    print("cidade ok", npr, "predios", narv, "arvores de rua", len(ESCADAS_MAO), "escadas de agarrar ->", gravar_escadas_json(("Predio_",)))

# ------------------------------------------------------------------ câmera / fotos / viewport
def enquadrar_topo():
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                r = [x for x in a.regions if x.type == 'WINDOW'][0]
                with bpy.context.temp_override(window=w, area=a, region=r):
                    bpy.ops.view3d.view_axis(type='TOP')
                    bpy.ops.view3d.view_all()
                return

def foto(nome, pos, alvo, orto=None, lente=35):
    cam = bpy.data.objects.get("Cam_foto")
    if cam is None:
        cd = bpy.data.cameras.new("Cam_foto"); cam = bpy.data.objects.new("Cam_foto", cd)
        bpy.context.scene.collection.objects.link(cam)
    cam.data.clip_end = 3000; cam.data.clip_start = 2.0
    sh = bpy.context.scene.display.shading
    sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_shadows = True; sh.show_cavity = False
    if orto:
        cam.data.type = 'ORTHO'; cam.data.ortho_scale = orto
    else:
        cam.data.type = 'PERSP'; cam.data.lens = lente
    cam.location = Vector(pos)
    dirv = (Vector(alvo) - Vector(pos)).normalized()
    cam.rotation_euler = dirv.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.camera = cam
    bpy.context.view_layer.update()
    w = bpy.context.scene.world or bpy.data.worlds.new("Ceu")
    bpy.context.scene.world = w; w.color = (0.45, 0.65, 0.9)
    sh.background_type = 'WORLD'
    bpy.ops.render.opengl(write_still=False, view_context=False)
    pasta = os.path.join(os.path.dirname(os.path.abspath(__file__)), "fotos"); os.makedirs(pasta, exist_ok=True)
    cam_path = os.path.join(pasta, nome + ".png")
    bpy.data.images["Render Result"].save_render(cam_path)
    return cam_path

ETAPAS = {"chao": etapa_chao, "campo": etapa_campo, "alameda": etapa_alameda, "palco": etapa_palco, "bosque": etapa_bosque, "lago": etapa_lago, "perimetro": etapa_perimetro, "cidade": etapa_cidade}

def etapa(nome):
    global PL, SORTEIO_PALMEIRA_EXTRA
    PL = None
    SORTEIO_PALMEIRA_EXTRA = nome != "bosque"   # o bosque mostrado foi gerado sem o sorteio extra
    rng.seed(7 + list(ETAPAS).index(nome))
    ETAPAS[nome]()
    bpy.context.view_layer.update()
