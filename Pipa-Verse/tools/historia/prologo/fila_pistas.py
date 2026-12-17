# Pistas do vento — Capítulo 1, Missão 1.3 ("Digo ensina leitura de vento usando sacolas, folhas, roupas no varal e outras pipas").
# Três peças independentes (cada uma um objeto-raiz, lei "mapa por objeto"), na origem, para o Unity posicionar na Vila:
#  Varal_Vento  — 2 postes de madeira, fio, 4 peças de roupa presas por pregadores (pano simulado, soprando para +x)
#  Sacola_Fio   — trecho de fio com uma sacola plástica enroscada (pano simulado inflado pelo vento)
#  Folha_Seca_* — 6 folhas secas (o Unity espalha e faz voar na direção do vento)
# Conferidor obrigatório (lei dos tecidos): nada dentro de nada, nada esticado com cara de rasgo, roupa presa no fio.
import bpy, bmesh, math, os, random
from mathutils import Vector
from mathutils.bvhtree import BVHTree

SAIDA = r"D:\Pipa Verse\Pipa-Verse\cenarios\vila\Pistas_Vento.blend"
PH = r"D:\Pipa Verse\Pipa-Verse\Texturas gratuitas\polyhaven"
random.seed(21)
bpy.ops.wm.read_homefile(use_empty=True)
bpy.data.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)
cena = bpy.context.scene
COL = bpy.data.collections.new("Pistas_Vento"); cena.collection.children.link(COL)


def mat_ph(nome, tex, escala=1.0, tinta=None, sheen=0.0):
    m = bpy.data.materials.new(nome); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    co = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (escala,) * 3
    nt.links.new(co.outputs["UV"], mp.inputs["Vector"])
    def img(arq, cor):
        p = os.path.join(PH, tex, arq)
        if not os.path.exists(p): return None
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(p, check_existing=True)
        if not cor: t.image.colorspace_settings.name = "Non-Color"
        nt.links.new(mp.outputs["Vector"], t.inputs["Vector"]); return t
    c = img("cor.jpg", True)
    if c:
        s = c.outputs["Color"]
        if tinta:
            mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs["Factor"].default_value = 1.0
            nt.links.new(s, mx.inputs[6]); mx.inputs[7].default_value = (*tinta, 1); s = mx.outputs[2]
        nt.links.new(s, b.inputs["Base Color"])
    r = img("rugosidade.jpg", False)
    if r: nt.links.new(r.outputs["Color"], b.inputs["Roughness"])
    n = img("normal.jpg", False)
    if n:
        nm = nt.nodes.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = 0.8
        nt.links.new(n.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    if sheen: b.inputs["Sheen Weight"].default_value = sheen
    return m


def mat_cor(nome, cor, rug=0.6, alpha=1.0, transm=0.0):
    m = bpy.data.materials.new(nome); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug
    b.inputs["Alpha"].default_value = alpha; b.inputs["Transmission Weight"].default_value = transm
    if alpha < 1 and hasattr(m, "surface_render_method"): m.surface_render_method = "BLENDED"
    return m


def obj(nome, faz, m=None, pai=None):
    bm = bmesh.new(); faz(bm); me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); COL.objects.link(o)
    if m: me.materials.append(m)
    if pai: o.parent = pai
    return o


def raiz(nome):
    e = bpy.data.objects.new(nome, None); COL.objects.link(e); return e


def cilindro(nome, a, b, r, m, pai, lados=10):
    a, b = Vector(a), Vector(b); d = b - a
    o = obj(nome, lambda bm: bmesh.ops.create_cone(bm, cap_ends=True, segments=lados, radius1=r, radius2=r, depth=d.length), m, pai)
    o.location = (a + b) / 2; o.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    for p in o.data.polygons: p.use_smooth = True
    return o


def chaikin(pts, n=1):
    for _ in range(n):
        nv = []
        for i in range(len(pts)):
            a, b = pts[i], pts[(i + 1) % len(pts)]
            nv += [(0.75 * a[0] + 0.25 * b[0], 0.75 * a[1] + 0.25 * b[1]), (0.25 * a[0] + 0.75 * b[0], 0.25 * a[1] + 0.75 * b[1])]
        pts = nv
    return pts


def espelhar(meio):
    return meio + [(-x, y) for (x, y) in reversed(meio) if x > 1e-6]


def dentro_pol(x, y, pol):
    d = False; j = len(pol) - 1
    for i in range(len(pol)):
        xi, yi = pol[i]; xj, yj = pol[j]
        if (yi > y) != (yj > y) and x < (xj - xi) * (y - yi) / (yj - yi + 1e-12) + xi: d = not d
        j = i
    return d


# contornos com a borda que vai no fio em y = +0,5 (camiseta pelos ombros, bermuda pelo cós)
CAMISETA = chaikin(espelhar([(0.0, 0.42), (0.10, 0.50), (0.24, 0.48), (0.50, 0.30), (0.43, 0.10), (0.30, 0.20), (0.31, -0.50), (0.0, -0.50)]))
BERMUDA = chaikin(espelhar([(0.0, 0.50), (0.42, 0.50), (0.46, 0.30), (0.50, -0.50), (0.07, -0.50), (0.0, 0.14)]))


def grade(nome, larg, alt, nx, ny, m, pai, contorno=None):
    """Pano vertical (plano x–z) com a borda de cima em z = 0, para pendurar; com contorno vira a peça de roupa."""
    def faz(bm):
        bmesh.ops.create_grid(bm, x_segments=nx, y_segments=ny, size=0.5)
        if contorno:
            fora = [f for f in bm.faces if not dentro_pol(f.calc_center_median().x, f.calc_center_median().y, contorno)]
            bmesh.ops.delete(bm, geom=fora, context="FACES")
            bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
            borda = [v for v in bm.verts if any(e.is_boundary for e in v.link_edges)]
            for _ in range(6):
                nov = {}
                for v in borda:
                    viz = [e.other_vert(v) for e in v.link_edges if e.is_boundary]
                    if len(viz) == 2 and v.co.y < 0.45: nov[v] = v.co * 0.5 + (viz[0].co + viz[1].co) * 0.25
                for v, c in nov.items(): v.co = c
        for v in bm.verts:
            v.co = Vector((v.co.x * larg, 0.0, (v.co.y - 0.5) * alt))
    o = obj(nome, faz, m, pai)
    uv = o.data.uv_layers.new(name="UV")
    for l in o.data.loops:
        v = o.data.vertices[l.vertex_index].co; uv.data[l.index].uv = (v.x / larg + 0.5, v.z / alt + 1.0)
    vg = o.vertex_groups.new(name="preso")
    topo = [v.index for v in o.data.vertices if v.co.z > -1e-4]
    vg.add(topo, 1.0, "REPLACE")
    o["arestas_repouso"] = [(o.data.vertices[e.vertices[0]].co - o.data.vertices[e.vertices[1]].co).length for e in o.data.edges]
    for p in o.data.polygons: p.use_smooth = True
    return o


def soprar(o, w, h, forca, semente):
    """Vento soprando para +y: o pano infla para trás conforme desce do fio (preso em cima), com ondas e rugas."""
    r = random.Random(semente); f1, f2 = r.uniform(0, 6.3), r.uniform(0, 6.3)
    orig = [v.co.copy() for v in o.data.vertices]
    for v in o.data.vertices:
        d = max(0.0, -v.co.z / h)                                  # 0 no fio, 1 na barra
        x = v.co.x / w
        bolsa = forca * h * (d ** 1.25) * (1.0 - 0.35 * (2 * x) ** 2)
        onda = 0.035 * h * d * math.sin(x * 9.0 + d * 5.0 + f1)
        ruga = 0.008 * math.sin(v.co.z * 38 + x * 6 + f2) * d
        v.co.y += bolsa + onda + ruga
        v.co.z += 0.18 * forca * h * d * d                          # levanta um pouco a barra (o vento ergue o pano)
        v.co.x += 0.04 * h * d * d * math.sin(f1)                   # e puxa de lado
    preservar_comprimento(o, orig, w / int(w / 0.02), h / int(h / 0.02))
    restricoes(o, orig)
    o.data.update()


def restricoes(o, orig, voltas=60):
    """Passe final: cada aresta volta ao comprimento original (o que ficou esticado encolhe), sem mexer no que está
    preso no fio."""
    vs = o.data.vertices
    preso = {v.index for v in vs if orig[v.index].z > -1e-4}
    ar = [(e.vertices[0], e.vertices[1], (orig[e.vertices[0]] - orig[e.vertices[1]]).length) for e in o.data.edges]
    for _ in range(voltas):
        for i, j, L0 in ar:
            a_, b_ = vs[i].co, vs[j].co
            d = b_ - a_; L = d.length
            if L <= L0 * 1.02 or L < 1e-9:
                continue
            corr = d * ((L - L0 * 1.0) / L)
            if i in preso and j in preso: continue
            if i in preso: b_ -= corr
            elif j in preso: a_ += corr
            else: a_ += corr * 0.5; b_ -= corr * 0.5


def preservar_comprimento(o, orig, passo_x, passo_z):
    """Tecido não estica: depois de inflar, cada fileira encolhe para o centro e cada coluna sobe, mantendo o
    comprimento original de cada segmento (o pano infla 'gastando' largura e altura, como pano de verdade)."""
    vs = o.data.vertices
    def niveis(vals):
        u = sorted(vals); out = []
        for v in u:
            if not out or v - out[-1] > 1e-4: out.append(v)
        return out
    nx_ = niveis([c.x for c in orig]); nz_ = niveis([c.z for c in orig])
    import bisect
    def idx(lst, v):
        k = bisect.bisect_left(lst, v - 1e-4); return k
    chave = lambda c: (idx(nx_, c.x), idx(nz_, c.z))
    arestas = {tuple(sorted(e.vertices)) for e in o.data.edges}
    liga = lambda i, j: tuple(sorted((i, j))) in arestas
    linhas, colunas = {}, {}
    for v in vs:
        cx, cz = chave(orig[v.index])
        linhas.setdefault(cz, []).append(v.index); colunas.setdefault(cx, []).append(v.index)
    for _ in range(3):
        for idx in linhas.values():                       # fileiras: do centro para as pontas
            idx.sort(key=lambda i: orig[i].x)
            meio = min(range(len(idx)), key=lambda k: abs(orig[idx[k]].x))
            for lado in (1, -1):
                k = meio + lado
                while 0 <= k < len(idx):
                    if not liga(idx[k - lado], idx[k]):
                        k += lado; continue           # vão (entre as pernas, manga): não liga pontos que não são vizinhos
                    a_, b_ = vs[idx[k - lado]].co, vs[idx[k]].co
                    seg0 = abs(orig[idx[k]].x - orig[idx[k - lado]].x)
                    dy, dz = b_.y - a_.y, b_.z - a_.z
                    dx = math.sqrt(max(seg0 * seg0 - dy * dy - dz * dz, (0.3 * seg0) ** 2))
                    b_.x = a_.x + lado * dx
                    k += lado
        for idx in colunas.values():                      # colunas: do fio para baixo
            idx.sort(key=lambda i: -orig[i].z)
            for k in range(1, len(idx)):
                if not liga(idx[k - 1], idx[k]):
                    continue
                a_, b_ = vs[idx[k - 1]].co, vs[idx[k]].co
                seg0 = abs(orig[idx[k - 1]].z - orig[idx[k]].z)
                dx, dy = b_.x - a_.x, b_.y - a_.y
                b_.z = a_.z - math.sqrt(max(seg0 * seg0 - dx * dx - dy * dy, (0.3 * seg0) ** 2))


def pano(o, massa=0.1, tensao=12, flexao=0.05, auto=True):
    c = o.modifiers.new("pano", "CLOTH"); s = c.settings
    s.quality = 10; s.mass = massa; s.tension_stiffness = tensao; s.compression_stiffness = tensao; s.shear_stiffness = tensao
    s.bending_stiffness = flexao; s.air_damping = 2.0; s.vertex_group_mass = "preso"
    me = o.data; aresta = sum((me.vertices[e.vertices[0]].co - me.vertices[e.vertices[1]].co).length for e in me.edges) / len(me.edges)
    cs = c.collision_settings; cs.use_collision = True; cs.distance_min = 0.004
    cs.use_self_collision = auto; cs.self_distance_min = min(0.004, aresta * 0.25)
    c.point_cache.frame_start = 1; c.point_cache.frame_end = 200
    return c


def simular(objs, quadros):
    cena.frame_start, cena.frame_end = 1, quadros + 1
    for f in range(1, quadros + 1):
        cena.frame_set(f)
    dg = bpy.context.evaluated_depsgraph_get()
    for o in objs:
        mw = o.matrix_world.copy()
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); velho = o.data
        o.modifiers.clear(); o.data = me; bpy.data.meshes.remove(velho)
        for p in me.polygons: p.use_smooth = True
    cena.frame_set(1)


# vento soprando para +x (o Unity gira a peça para a direção do vento do jogo)
fld = bpy.data.objects.new("Campo_Vento", None); cena.collection.objects.link(fld)
bpy.context.view_layer.objects.active = fld
_j = bpy.context.window_manager.windows[0]; _a = next(x for x in _j.screen.areas if x.type == "VIEW_3D")
with bpy.context.temp_override(window=_j, area=_a, region=[g for g in _a.regions if g.type == "WINDOW"][0], object=fld, active_object=fld):
    bpy.ops.object.forcefield_toggle()
fld.field.type = "WIND"

# ======================================================================= VARAL
m_madeira = mat_ph("Madeira_Poste", "wood_table_worn", 1.0)
m_fio = mat_cor("Fio_Nylon", (0.85, 0.85, 0.82), 0.4)
m_pregador = mat_cor("Pregador", (0.95, 0.75, 0.2), 0.5)
V = raiz("Varal_Vento")
L = 3.35; HF = 1.85
cilindro("Varal_Poste_A", (0, 0, 0), (0, 0, 2.0), 0.035, m_madeira, V)
cilindro("Varal_Poste_B", (L, 0, 0), (L, 0, 2.0), 0.035, m_madeira, V)
cilindro("Varal_Fio", (0, 0, HF), (L, 0, HF - 0.03), 0.004, m_fio, V, 6)
fio_z = lambda px: HF - 0.03 * px / L
VARAL_DIR = os.path.join(os.path.dirname(SAIDA), "..", "Varal")   # cenarios/Varal


def pregador(nome, px):
    cilindro(nome, (px, 0, fio_z(px) + 0.025), (px, 0, fio_z(px) - 0.05), 0.008, m_pregador, V, 6)


def camiseta_dele(arq, escala, nome, xc, forca, semente):
    """Camiseta do Eduardo (cenarios/Varal): sai do formato 'vestida', fica achatada como roupa pendurada, presa pelos
    ombros no fio e com a barra soprada pelo vento (sem esticar o tecido). Peças duplicadas do arquivo saem."""
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(VARAL_DIR, arq))
    novos = [o for o in bpy.data.objects if o not in antes]
    bpy.context.view_layer.update()
    partes, vistos = [], []
    for o in novos:
        if o.type != "MESH":
            continue
        me = o.data.copy(); me.transform(o.matrix_world)
        assinatura = (len(me.vertices), tuple(round(c, 3) for c in me.vertices[0].co) if len(me.vertices) else ())
        if assinatura in vistos:
            bpy.data.meshes.remove(me); continue                   # duplicada (malha dentro de malha) — fora
        vistos.append(assinatura)
        p = bpy.data.objects.new(f"{nome}_{len(partes)}", me); COL.objects.link(p); partes.append(p)
    for o in novos:
        bpy.data.objects.remove(o, do_unlink=True)
    # escala, achatamento (pendurada) e posição: ombros no fio
    vs_all = [v for p in partes for v in p.data.vertices]
    for v in vs_all: v.co *= escala
    xs = [v.co.x for v in vs_all]; ys = [v.co.y for v in vs_all]; zs = [v.co.z for v in vs_all]
    cx, cy, top, bot = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, max(zs), min(zs)
    h = top - bot
    for v in vs_all:
        v.co = Vector((v.co.x - cx + xc, (v.co.y - cy) * 0.38, v.co.z - top + fio_z(xc) - 0.008))
    # presa por dois pregadores, a camiseta gira inteira em volta do fio com o vento (rotação: o tecido não estica)
    ang = math.radians(forca * 90.0)
    topo = fio_z(xc) - 0.008
    for p in partes:
        p["arestas_repouso"] = [(p.data.vertices[e.vertices[0]].co - p.data.vertices[e.vertices[1]].co).length for e in p.data.edges]
        for v in p.data.vertices:
            y, z = v.co.y, v.co.z - topo
            v.co.y = y * math.cos(ang) - z * math.sin(ang)
            v.co.z = topo + y * math.sin(ang) + z * math.cos(ang)
        p.data.update(); p.parent = V
        for pl in p.data.polygons: pl.use_smooth = True
    for k, dx in enumerate((-0.15, 0.15)):
        pregador(f"Pregador_{nome}_{k}", xc + dx)
    return partes


# toalhas com texturas reais (atoalhado felpudo e tecido xadrez de toalha) e as duas camisetas do Eduardo
m_toalha = mat_ph("Toalha_Atoalhada", "terry_cloth", 2.5, None, 0.7)
m_xadrez = mat_ph("Toalha_Xadrez", "fabric_pattern_07", 2.0, None, 0.5)
pecas_varal = []          # cada item = lista de objetos de UMA peça
x = 0.12
for tipo, arg in (("toalha", ("Toalha_Atoalhada", 0.62, 0.9, m_toalha)), ("camiseta", ("camiseta.glb", 1.0, "Camiseta_Branca", 0.672)),
                  ("toalha", ("Toalha_Xadrez", 0.9, 1.05, m_xadrez)), ("camiseta", ("camiseta 2.glb", 0.001, "Camiseta_Vermelha", 0.667))):
    if tipo == "toalha":
        nome, w, h, m = arg
        o = grade(nome, w, h, int(w / 0.02), int(h / 0.02), m, V)
        o.location = (x + w / 2, 0.0, fio_z(x + w / 2) - 0.005)
        soprar(o, w, h, 0.35 if w < 0.8 else 0.42, len(pecas_varal))
        pecas_varal.append([o])
        for k, px in enumerate((x + 0.05, x + w - 0.05)):
            pregador(f"Pregador_{nome}_{k}", px)
    else:
        arq, esc, nome, w = arg
        pecas_varal.append(camiseta_dele(arq, esc, nome, x + w / 2, 0.22, len(pecas_varal)))
    x += w + 0.07
roupas = [p for peca in pecas_varal for p in peca]
fld.location = (L / 2, -1.5, 1.2)
fld.field.strength = 30.0; fld.field.flow = 0.6; fld.field.noise = 2.5; fld.field.seed = 3
# o vento empurra para +y (a roupa estufa para um lado só) — campo virado para +y
fld.rotation_euler = (math.radians(-90), 0, 0)

# ======================================================================= SACOLA PRESA NO FIO
S = raiz("Sacola_Fio")
cilindro("Sacola_Fio_Trecho", (-1.5, 0, 0), (1.5, 0, 0), 0.006, mat_cor("Fio_Eletrico", (0.08, 0.08, 0.09), 0.5), S, 6)
m_sacola = mat_cor("Sacola_Plastica", (0.95, 0.95, 0.97), 0.25, 0.85, 0.3)
S.location = (0.0, 2.5, 1.9)
def faz_saco(bm):
    # corpo estufado (elipsoide aberto em cima), soprado para +y, com vincos de plástico
    bmesh.ops.create_uvsphere(bm, u_segments=28, v_segments=18, radius=1.0)
    abertos = [f for f in bm.faces if f.calc_center_median().z > 0.62]
    bmesh.ops.delete(bm, geom=abertos, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    r = random.Random(4)
    for v in bm.verts:
        x, y, z = v.co
        d = (0.62 - z) / 1.62                                      # 0 na boca, 1 no fundo
        v.co = Vector((x * 0.14, y * 0.11 + 0.10 * d * d, z * 0.17 - 0.24))
        ang = math.atan2(y, x)
        v.co += Vector((math.cos(ang), math.sin(ang), 0)) * (0.006 * math.sin(ang * 7 + z * 9) + 0.003 * r.uniform(-1, 1))
sac = obj("Sacola", faz_saco, m_sacola, S)
for p in sac.data.polygons: p.use_smooth = True
sac.modifiers.new("espessura", "SOLIDIFY").thickness = 0.0015
sac["arestas_repouso"] = [(sac.data.vertices[e.vertices[0]].co - sac.data.vertices[e.vertices[1]].co).length for e in sac.data.edges]
# alças: da boca até o nó no fio (duas fitas curvas)
for k, sx in enumerate((-1, 1)):
    pts = [Vector((sx * 0.11, 0.0, -0.135)), Vector((sx * 0.09, -0.01, -0.07)), Vector((sx * 0.04, -0.005, -0.015)), Vector((0.0, 0.0, 0.0))]
    for s in range(len(pts) - 1):
        cilindro(f"Sacola_Alca_{k}_{s}", pts[s], pts[s + 1], 0.006, m_sacola, S, 6)
cilindro("Sacola_No_A", (-0.02, -0.006, 0.0), (0.02, -0.006, 0.0), 0.012, m_sacola, S, 8)

# ======================================================================= FOLHAS SECAS
m_folha = mat_cor("Folha_Seca", (0.55, 0.38, 0.16), 0.8)
for i in range(6):
    def faz(bm, k=i):
        n = 9; vs = []
        for j in range(n):
            t = j / (n - 1); w = math.sin(t * math.pi) * (0.035 + 0.01 * (k % 3)); y = (t - 0.5) * 0.12
            vs.append((w, y));
        cont = [bm.verts.new((x, y, 0.004 * math.sin(y * 40))) for (x, y) in vs] + [bm.verts.new((-x, y, 0.004 * math.sin(y * 40))) for (x, y) in reversed(vs[1:-1])]
        bm.faces.new(cont)
    f = obj(f"Folha_Seca_{i}", faz, m_folha)
    f.location = (i * 0.25, -2.5, 0.0)
    s_ = f.modifiers.new("espessura", "SOLIDIFY"); s_.thickness = 0.001

# ======================================================================= conferidor (lei dos tecidos)
def bvh(o):
    dg = bpy.context.evaluated_depsgraph_get(); ev = o.evaluated_get(dg); me = ev.to_mesh()
    vs = [o.matrix_world @ v.co for v in me.vertices]; ps = [list(p.vertices) for p in me.polygons]; ev.to_mesh_clear()
    return BVHTree.FromPolygons(vs, ps), vs

erros = 0; rel = []
for o in roupas + [sac]:
    me = o.data; rep = list(o["arestas_repouso"])
    est = [(me.vertices[e.vertices[0]].co - me.vertices[e.vertices[1]].co).length / max(rep[i], 1e-6) for i, e in enumerate(me.edges)]
    ruins = sum(1 for r in est if r > 1.35); erros += ruins
    rel.append(f"  {o.name}: esticão máx {max(est):.2f} (ruins {ruins})")
# peças diferentes não se cruzam (interseção de malhas, BVH)
for i in range(len(pecas_varal) - 1):
    for pa in pecas_varal[i]:
        for pb in pecas_varal[i + 1]:
            a, _ = bvh(pa); b, _ = bvh(pb); cruz = a.overlap(b)
            if cruz: rel.append(f"  CRUZAM: {pa.name} × {pb.name} ({len(cruz)} pares)"); erros += len(cruz)
# presas no fio: o ponto mais alto de cada peça fica na altura do fio (±2 cm)
for peca in pecas_varal:
    pts = [o.matrix_world @ v.co for o in peca for v in o.data.vertices]
    alto = max(pts, key=lambda p: p.z)
    alvo = fio_z(alto.x)
    if abs(alto.z - alvo) > 0.02: rel.append(f"  SOLTA DO FIO: {peca[0].name} topo {alto.z:.3f} × fio {alvo:.3f}"); erros += 1
print("CONFERÊNCIA pistas do vento:", erros); print("\n".join(rel))
if erros == 0:
    os.makedirs(os.path.dirname(SAIDA), exist_ok=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.data.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)
    bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
    print("APROVADO NO CONFERIDOR — salvo", SAIDA)
else:
    print("REPROVADO NO CONFERIDOR — não salvo")
