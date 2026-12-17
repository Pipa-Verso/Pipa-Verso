# PISTA_SkateReelo — praça de skate (17/10/2026, pedido do Eduardo: pistas nos bairros, sem low poly, textura realista).
# Medidas de pista de verdade: quarter pipes de 1,2 m (raio 1,8) e 1,5 m (raio 2,2) com coping de aço Ø 60 mm; funbox de
# 0,6 m com bancos 1:2,7 e cantoneiras; ledge de 0,45 m com cantoneira; manual pad de 0,20 m; escada de 3 degraus
# (0,17 × 0,35) com corrimão Ø 50 mm a 0,80 m; flat bar de 0,35 m; banco inclinado (bank) de 0,6 m; bancos e postes.
# Texturas PBR CC0: concreto liso (Poly Haven smooth_concrete_floor) nas superfícies de andar, concreto (ambientCG
# Concrete034) no piso, aço (ambientCG Metal032) em coping/cantoneiras/corrimãos, metal pintado (Metal049A) nas grades.
# Grind: cada borda/corrimão deslizável ganha um colisor fino "Grind_<tipo>_<n>" (coleção GRIND, invisível) ao longo do
# eixo onde o truck/a prancha encosta, para o sistema de grind do Unity.
# Coordenadas locais: x −16..16, y −11..11, chão (topo da laje) em z = 0.
import bpy, bmesh, math, os, sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\lojas_rodas")
import rodas_lib as R; importlib.reload(R)
L = R.L
from mathutils import Vector, Matrix

TG = r"D:\Pipa Verse\Pipa-Verse\Texturas gratuitas" + "\\"
NOME = "PISTA_SkateReelo"

# ---------------------------------------------------------------- materiais PBR de imagem (cor, normal GL, rugosidade, metal)
def mat_img(nome, cor, normal, rug, metal=None, tinta=None, escala=2.0, metal_valor=0.0, normal_forca=1.0):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); b = nt.nodes.new("ShaderNodeBsdfPrincipled"); nt.links.new(b.outputs[0], out.inputs[0])
    tc = nt.nodes.new("ShaderNodeTexCoord")
    def img(caminho, nc):
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(caminho, check_existing=True)
        t.image.colorspace_settings.name = "Non-Color" if nc else "sRGB"; nt.links.new(tc.outputs["UV"], t.inputs["Vector"]); return t
    tcor = img(cor, False)
    if tinta:
        mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs["Factor"].default_value = 1.0
        mix.inputs[7].default_value = L.cor_hex(tinta); nt.links.new(tcor.outputs["Color"], mix.inputs[6]); nt.links.new(mix.outputs[2], b.inputs["Base Color"])
    else:
        nt.links.new(tcor.outputs["Color"], b.inputs["Base Color"])
    nt.links.new(img(rug, True).outputs["Color"], b.inputs["Roughness"])
    nm = nt.nodes.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = normal_forca
    nt.links.new(img(normal, True).outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    if metal: nt.links.new(img(metal, True).outputs["Color"], b.inputs["Metallic"])
    else: b.inputs["Metallic"].default_value = metal_valor
    m["escala_uv"] = escala; m["imagens"] = {"cor": cor, "normal": normal, "rug": rug, "metal": metal or "", "tinta": tinta or ""}
    m.diffuse_color = L.cor_hex(tinta) if tinta else (0.6, 0.6, 0.6, 1)
    return m

PH = TG + r"polyhaven" + "\\"
AC = TG + r"ambientcg" + "\\"
M = {
    # concreto cinza-claro (Concrete034) nas superfícies de andar e nas laterais; o piso um tom mais escuro e gasto
    "Liso": mat_img("MAT_Pista_ConcretoLiso", TG + r"concreto\concreto_cor.jpg", TG + r"concreto\concreto_normal.jpg", TG + r"concreto\concreto_rugosidade.jpg", escala=3.0),
    "Piso": mat_img("MAT_Pista_Piso", TG + r"concreto\concreto_cor.jpg", TG + r"concreto\concreto_normal.jpg", TG + r"concreto\concreto_rugosidade.jpg", tinta="#cfcbc3", escala=4.0, normal_forca=1.4),
    "Lateral": mat_img("MAT_Pista_ConcretoLateral", TG + r"concreto\concreto_cor.jpg", TG + r"concreto\concreto_normal.jpg", TG + r"concreto\concreto_rugosidade.jpg", tinta="#e2ded6", escala=2.0),
    "Aco": mat_img("MAT_Pista_Aco", AC + r"Metal032\Metal032_2K-JPG_Color.jpg", AC + r"Metal032\Metal032_2K-JPG_NormalGL.jpg", AC + r"Metal032\Metal032_2K-JPG_Roughness.jpg", AC + r"Metal032\Metal032_2K-JPG_Metalness.jpg", escala=0.6),
    "Amarelo": mat_img("MAT_Pista_GradeAmarela", AC + r"Metal049A\Metal049A_2K-JPG_Color.jpg", AC + r"Metal049A\Metal049A_2K-JPG_NormalGL.jpg", AC + r"Metal049A\Metal049A_2K-JPG_Roughness.jpg", tinta="#f2b52a", escala=0.8, metal_valor=0.3),
    "Chapa": mat_img("MAT_Pista_ChapaXadrez", PH + r"metal_plate\diff.jpg", PH + r"metal_plate\nor_gl.jpg", PH + r"metal_plate\rough.jpg", PH + r"metal_plate\metal.jpg", escala=1.2),
}

col = L.colecao(NOME); L.limpar_colecao(col)
cg = L.colecao("GRIND", col)
raiz = L.vazio(NOME, col)

def caixa(n, x0, x1, y0, y1, z0, z1, m, bevel=0.012, pai=None, rot=(0, 0, 0)):
    return L.caixa_bevel(n, col, pai or raiz, (x1 - x0, y1 - y0, z1 - z0), ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), m, bevel=bevel, seg=2 if bevel else 1, rot=rot)

def perfil(n, pts, y0, y1, m, pai=None, bevel=0.01):
    """Polígono no plano XZ extrudado de y0 a y1 (sólido, quinas chanfradas)."""
    return L.poligono(n, col, pai or raiz, pts, y1 - y0, (0, y1, 0), m, bevel=bevel)

grinds = []
def grind(n, a, b, tipo):
    """Colisor fino ao longo do eixo de grind (a→b, no topo da borda), invisível; o Unity lê o nome e a direção."""
    a, b = Vector(a), Vector(b); d = b - a
    o = L.caixa_bevel(f"Grind_{tipo}_{n}", col, raiz, (0.04, d.length, 0.04), (a + b) / 2, None, bevel=0)
    o.rotation_euler = d.to_track_quat('Y', 'Z').to_euler()
    for c in list(o.users_collection): c.objects.unlink(o)
    cg.objects.link(o); o.display_type = 'WIRE'; o.hide_render = True
    o["grind_tipo"] = tipo; o["grind_a"] = list(a); o["grind_b"] = list(b)
    grinds.append(o.name)
    return o

# ---------------------------------------------------------------- laje: placas de 4 × 4 m com junta de 1 cm, borda de 15 cm
lj = L.vazio("Laje", col, raiz)
for i in range(8):
    for j in range(6):
        x0, y0 = -16 + i * 4, -11 + j * 22 / 6
        caixa(f"Laje_{i}_{j}", x0 + 0.005, x0 + 4 - 0.005, y0 + 0.005, y0 + 22 / 6 - 0.005, -0.15, 0.0, M["Piso"], bevel=0.004, pai=lj)
caixa("Laje_Base", -16, 16, -11, 11, -0.3, -0.012, M["Lateral"], bevel=0.0, pai=lj)

# ---------------------------------------------------------------- quarter pipes
def quarter(nome, xb, sentido, H, Rr, deck, y0, y1, chapa=False):   # 19/10: sem chapa no pé da rampa (Eduardo: skatista cai)
    """Quarter pipe: base da transição em x = xb, sobe para o lado 'sentido' (−1 = para −x). Devolve x do lábio."""
    g = L.vazio(nome, col, raiz)
    amax = math.acos(1 - H / Rr); n = 40
    arco = [(xb + sentido * Rr * math.sin(amax * k / n), Rr - Rr * math.cos(amax * k / n)) for k in range(n + 1)]
    xl = arco[-1][0]; xt = xl + sentido * deck
    pts = [(xb - sentido * 0.0, 0.0)] + arco[1:] + [(xt, H), (xt, 0.0)]
    if sentido > 0: pts = list(reversed(pts))
    perfil(nome + "_Transicao", pts, y0, y1, M["Liso"], pai=g)
    # coping de aço no lábio (meio para fora, como na pista de verdade)
    c = L.cilindro(nome + "_Coping", col, g, 0.03, y1 - y0, (xl + sentido * 0.012, (y0 + y1) / 2, H - 0.006), M["Aco"], rot=(math.radians(90), 0, 0), seg=24)
    grind(nome + "_coping", (xl, y0 + 0.2, H + 0.03), (xl, y1 - 0.2, H + 0.03), "coping")
    # chapa xadrez no pé da transição (protege a emenda com o chão)
    if chapa:
        caixa(nome + "_Chapa", min(xb, xb - sentido * 0.5), max(xb, xb - sentido * 0.5), y0 + 0.05, y1 - 0.05, 0.0, 0.006, M["Chapa"], bevel=0.002, pai=g)   # no chão, na frente da transição
    # guarda-corpo amarelo na beira de trás do deck: 3 postes e 2 tubos
    for k, yy in enumerate((y0 + 0.1, (y0 + y1) / 2, y1 - 0.1)):
        L.cilindro(f"{nome}_GuardaPoste_{k}", col, g, 0.022, 1.0, (xt - sentido * 0.08, yy, H + 0.5), M["Amarelo"], seg=16, bevel=0.004)
    for k, zz in enumerate((H + 0.5, H + 0.98)):
        L.cilindro(f"{nome}_GuardaTubo_{k}", col, g, 0.022, y1 - y0 - 0.2, (xt - sentido * 0.08, (y0 + y1) / 2, zz), M["Amarelo"], rot=(math.radians(90), 0, 0), seg=16)
    return xl

xl_o = quarter("QP_Oeste", -13.2, -1, 1.2, 1.8, 1.2, -5.0, 5.0)
xl_l = quarter("QP_Leste", 12.6, 1, 1.5, 2.2, 1.0, -4.0, 4.0)

# ---------------------------------------------------------------- funbox central com cantoneiras nos dois lados
fb = L.vazio("Funbox", col, raiz)
perfil("Funbox_Corpo", [(-3.0, 0.0), (-1.4, 0.6), (1.4, 0.6), (3.0, 0.0)], -1.5, 1.5, M["Liso"], pai=fb)
for s in (-1, 1):
    y = s * 1.5
    L.poligono(f"Funbox_Cantoneira_{s}", col, fb, [(-1.4, 0.6), (1.4, 0.6), (1.4, 0.55), (-1.4, 0.55)], 0.006, (0, y + (0.006 if s > 0 else 0.0), 0), M["Aco"], bevel=0.001)
    L.caixa_bevel(f"Funbox_Cantoneira_Topo_{s}", col, fb, (2.8, 0.05, 0.006), (0, y - s * 0.025, 0.603), M["Aco"], bevel=0.001, seg=1)
    grind(f"funbox_{s}", (-1.3, y, 0.6), (1.3, y, 0.6), "ledge")
L.cilindro("Funbox_Rail", col, fb, 0.025, 2.4, (0, 0, 0.6 + 0.3), M["Aco"], rot=(0, math.radians(90), 0), seg=20)
for k, x in enumerate((-1.1, 1.1)):
    L.cilindro(f"Funbox_Rail_Pe_{k}", col, fb, 0.02, 0.3, (x, 0, 0.75), M["Aco"], seg=16)
grind("funbox_rail", (-1.2, 0, 0.925), (1.2, 0, 0.925), "rail")

# ---------------------------------------------------------------- ledge e manual pad (cantoneira nas quinas de cima)
def bloco_cantoneira(nome, x0, x1, y0, y1, h, cantos=("y0", "y1")):
    g = L.vazio(nome, col, raiz)
    caixa(nome + "_Corpo", x0, x1, y0, y1, 0.0, h, M["Liso"], bevel=0.006, pai=g)
    for c in cantos:
        y = y0 if c == "y0" else y1; s = -1 if c == "y0" else 1
        ya, yb = sorted((y - s * 0.05, y)); caixa(f"{nome}_Cantoneira_{c}_Topo", x0 + 0.02, x1 - 0.02, ya, yb, h, h + 0.006, M["Aco"], bevel=0.001, pai=g)
        ya, yb = sorted((y, y + s * 0.006)); caixa(f"{nome}_Cantoneira_{c}_Lado", x0 + 0.02, x1 - 0.02, ya, yb, h - 0.05, h + 0.006, M["Aco"], bevel=0.001, pai=g)
        grind(f"{nome}_{c}", (x0 + 0.1, y, h + 0.006), (x1 - 0.1, y, h + 0.006), "ledge")
    return g
bloco_cantoneira("Ledge", -9.0, -3.0, 6.5, 7.0, 0.45)
bloco_cantoneira("ManualPad", 5.0, 10.0, 5.5, 7.5, 0.2)

# ---------------------------------------------------------------- escada de 3 degraus com corrimão central e bank ao lado
es = L.vazio("Escada", col, raiz)
H3 = 0.51
caixa("Escada_Plataforma", -11.0, -1.5, -11.0, -9.0, 0.0, H3, M["Liso"], bevel=0.008, pai=es)
for k in range(2):                                    # 3 espelhos de 0,17: 0,51 → 0,34 → 0,17 → chão
    y0 = -9.0 + k * 0.35
    caixa(f"Escada_Degrau_{k}", -9.0, -3.5, y0, y0 + 0.35, 0.0, H3 - 0.17 * (k + 1), M["Liso"], bevel=0.006, pai=es)
# corrimão central: postes nas pontas e tubo paralelo à linha dos degraus, 0,80 m acima do bico
xr = -6.25
pa = Vector((xr, -10.2, H3 + 0.8)); pb = Vector((xr, -9.0, H3 + 0.8)); pc = Vector((xr, -7.95, 0.8)); pd = Vector((xr, -7.2, 0.8))
def tubo_reto(n, pts, r, m, pai):
    """Tubo com trechos retos e dobras (corrimão de verdade), não curva suave."""
    cu = bpy.data.curves.new(n, 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = r; cu.bevel_resolution = 4; cu.use_fill_caps = True
    sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
    for q, v in zip(sp.points, pts): q.co = (v.x, v.y, v.z, 1)
    return L.ligar(bpy.data.objects.new(n, cu), col, pai, m)
tubo_reto("Escada_Corrimao", [pa, pb, pc, pd], 0.025, M["Aco"], es)
for k, p in enumerate((pa, pb, pd)):
    base = 0.0 if p is pd else H3
    L.cilindro(f"Escada_Corrimao_Poste_{k}", col, es, 0.025, p.z - base, (p.x, p.y, (p.z + base) / 2), M["Aco"], seg=16)
grind("escada_corrimao", tuple(pb), tuple(pc), "corrimao")
grind("escada_borda", (-8.9, -9.0, H3), (-3.6, -9.0, H3), "ledge")
# bank (rampa inclinada) ao lado da escada, da plataforma até o chão
bm = bmesh.new()
v = [bm.verts.new(p) for p in ((-3.5, -9.0, 0.0), (-1.5, -9.0, 0.0), (-1.5, -9.0, H3), (-3.5, -9.0, H3), (-3.5, -7.6, 0.0), (-1.5, -7.6, 0.0))]
for f in ((0, 1, 2, 3), (3, 2, 5, 4), (0, 3, 4), (1, 5, 2), (0, 4, 5, 1)):
    bm.faces.new([v[i] for i in f])
bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
bmesh.ops.bevel(bm, geom=[e for e in bm.edges if e.calc_face_angle(0) > 0.6], offset=0.008, segments=2, affect='EDGES')
me = bpy.data.meshes.new("Escada_Bank"); bm.to_mesh(me); bm.free()
L.ligar(bpy.data.objects.new("Escada_Bank", me), col, es, M["Liso"])

# ---------------------------------------------------------------- flat bar e kicker/bank solto
fbar = L.vazio("FlatBar", col, raiz)
caixa("FlatBar_Tubo", 2.5, 8.5, -6.03, -5.97, 0.32, 0.38, M["Aco"], bevel=0.006, pai=fbar)
for k, x in enumerate((3.0, 8.0)):
    caixa(f"FlatBar_Pe_{k}", x - 0.03, x + 0.03, -6.03, -5.97, 0.0, 0.32, M["Aco"], bevel=0.004, pai=fbar)
    caixa(f"FlatBar_Sapata_{k}", x - 0.15, x + 0.15, -6.15, -5.85, 0.0, 0.012, M["Aco"], bevel=0.003, pai=fbar)
grind("flatbar", (2.6, -6.0, 0.38), (8.4, -6.0, 0.38), "rail")
bk = L.vazio("Bank", col, raiz)
bm = bmesh.new()
v = [bm.verts.new(p) for p in ((9.0, -5.0, 0.0), (12.5, -5.0, 0.0), (12.5, -8.0, 0.6), (9.0, -8.0, 0.6), (9.0, -9.0, 0.6), (12.5, -9.0, 0.6), (9.0, -9.0, 0.0), (12.5, -9.0, 0.0))]
for f in ((0, 1, 2, 3), (3, 2, 5, 4), (4, 5, 7, 6), (0, 3, 4, 6), (1, 7, 5, 2), (0, 6, 7, 1)):
    bm.faces.new([v[i] for i in f])
bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
bmesh.ops.bevel(bm, geom=[e for e in bm.edges if e.calc_face_angle(0) > 0.3], offset=0.01, segments=2, affect='EDGES')
me = bpy.data.meshes.new("Bank_Corpo"); bm.to_mesh(me); bm.free()
L.ligar(bpy.data.objects.new("Bank_Corpo", me), col, bk, M["Liso"])
L.cilindro("Bank_Coping", col, bk, 0.03, 3.5, (10.75, -9.0, 0.594), M["Aco"], rot=(0, math.radians(90), 0), seg=24)
grind("bank", (9.1, -9.0, 0.63), (12.4, -9.0, 0.63), "coping")

# ---------------------------------------------------------------- bancos de concreto e postes de luz (asset Elementos Cenario/Postes)
for k, (x, y, rz) in enumerate(((-14.5, 9.0, 0), (0.0, 10.2, 0), (14.5, 9.0, 0))):
    caixa(f"Banco_{k}_Assento", x - 1.0, x + 1.0, y - 0.25, y + 0.25, 0.4, 0.46, M["Liso"], bevel=0.01)
    for s in (-1, 1):
        caixa(f"Banco_{k}_Pe_{s}", x + s * 0.8 - 0.1, x + s * 0.8 + 0.1, y - 0.22, y + 0.22, 0.0, 0.4, M["Lateral"], bevel=0.008)
fpost = r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Postes\brazilian_streetlight.glb"
fonte = bpy.data.collections.get("_Fonte_Poste")
if fonte is None:
    fonte = bpy.data.collections.new("_Fonte_Poste"); bpy.context.scene.collection.children.link(fonte)
    antes = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=fpost)
    for o in set(bpy.data.objects) - antes:
        for c in list(o.users_collection): c.objects.unlink(o)
        fonte.objects.link(o)
    for lc in bpy.context.view_layer.layer_collection.children:
        if lc.name == "_Fonte_Poste": lc.exclude = True
bpy.context.view_layer.update()
objs = [o for o in fonte.objects if o.type == 'MESH']
a, b = R.bounds(objs); alt = b.z - a.z; esc = 7.0 / alt if alt > 0 else 1.0
piv = Vector(((a.x + b.x) / 2, (a.y + b.y) / 2, a.z))
for k, (x, y, rz) in enumerate(((-15.4, -10.4, 45), (15.4, -10.4, 135), (-15.4, 10.4, -45), (15.4, 10.4, -135))):
    g = L.vazio(f"Poste_{k}", col, raiz)
    for o in objs: R.copia(o, f"Poste_{k}_{o.name[:16]}", col, g, R.M_alvo((x, y, 0), (0, 0, rz), esc, piv))

# ---------------------------------------------------------------- pixações nas laterais (Elementos Cenario/Pixacoes, decalque com alfa)
PX = r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Pixacoes" + "\\"
def pix(n, arq, centro, normal, larg):
    im = bpy.data.images.load(PX + arq, check_existing=True)
    m = bpy.data.materials.get("MAT_Pix_" + arq) or bpy.data.materials.new("MAT_Pix_" + arq)
    m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.get("img") or nt.nodes.new("ShaderNodeTexImage"); t.name = "img"; t.image = im
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"]); nt.links.new(t.outputs["Alpha"], b.inputs["Alpha"])
    b.inputs["Roughness"].default_value = 0.85
    try: m.surface_render_method = 'DITHERED'
    except Exception: m.blend_method = 'CLIP'
    h = larg * im.size[1] / max(1, im.size[0])
    bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=0.5)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops: l[uv].uv = (l.vert.co.x + 0.5, l.vert.co.y + 0.5)
    me = bpy.data.meshes.new(n); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(n, me); col.objects.link(o); o.parent = raiz
    o.scale = (larg, h, 1); o.rotation_euler = Vector(normal).to_track_quat('Z', 'Y').to_euler(); o.location = Vector(centro) + Vector(normal) * 0.004
    o.data.materials.append(m)
    return o
pix("Pix_QP_Oeste_Tras", "3.png", (xl_o - 1.2, 0.0, 0.62), (-1, 0, 0), 1.4)   # parede de trás = lábio − deck
pix("Pix_Ledge", "7.png", (-6.0, 7.0, 0.22), (0, 1, 0), 1.6)
pix("Pix_Escada", "5.png", (-6.5, -11.0, 0.26), (0, -1, 0), 2.2)
pix("Pix_Bank", "9.png", (10.75, -9.0, 0.3), (0, -1, 0), 1.6)

# ---------------------------------------------------------------- UV em caixa na escala do mundo (por material)
bpy.context.view_layer.update()
for o in col.all_objects:
    if o.type != 'MESH' or o.name.startswith(("Grind_", "Pix_", "Poste_")) or not o.material_slots or o.material_slots[0].material is None: continue
    m = o.material_slots[0].material
    if "escala_uv" not in m: continue
    if o.data.users > 1: o.data = o.data.copy()
    R.uv_caixa(o, m["escala_uv"])
L.para_malha(col)
# sombreado: liso nas curvas, quina viva acima de 35° (o "auto smooth" de antes, gravado nas arestas)
for o in col.all_objects:
    if o.type != 'MESH' or o.name.startswith(("Grind_", "Pix_", "Poste_")): continue
    bm = bmesh.new(); bm.from_mesh(o.data)
    for f in bm.faces: f.smooth = True
    for e in bm.edges: e.smooth = not (len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(35))
    bm.to_mesh(o.data); bm.free()
bpy.context.view_layer.update()
print("pista pronta:", len(col.all_objects), "objetos, triângulos", L.triangulos(col), "grinds", len(grinds))
R.mostrar((0, 0, 0.5), (60, 0, 210), 34)
bpy.ops.wm.save_mainfile()
