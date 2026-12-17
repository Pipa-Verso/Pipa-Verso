# Casa do jogador (G129) por dentro — 16/10/2026, pedido do Eduardo ("Quero" um quarto/garagem de verdade para o baú).
# Base: o quarto da criança APROVADO no Prólogo (é o quarto antigo do jogador). Acrescenta:
#  - Baú da casa (Bíblia P1 "casa segura": o baú guarda o estoque) — madeira PBR com cantoneiras, ferrolho e alças de metal
#  - Garagem do outro lado da porta do quarto (Bíblia P1: "a casa dispõe da garagem para guardar a bicicleta"):
#    piso de concreto, paredes rebocadas, portão de enrolar, prateleira de ferro, lâmpada tubular, vaga da bike
# Rodar pela fila do Blender da casa (tools/historia/casa/bl.sh). Conferidor no fim: nada dentro de nada.
import bpy, bmesh, math, os
from mathutils import Vector

PH = r"D:\Pipa Verse\Pipa-Verse\Texturas gratuitas\polyhaven"
TG = r"D:\Pipa Verse\Pipa-Verse\Texturas gratuitas"
SAIDA = r"D:\Pipa Verse\Pipa-Verse\cenarios\casa_jogador\Casa_G129.blend"


# ------------------------------------------------------------------ materiais
def _img(nt, mp, p, cor):
    if not os.path.exists(p):
        return None
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(p, check_existing=True)
    if not cor:
        t.image.colorspace_settings.name = "Non-Color"
    nt.links.new(mp.outputs["Vector"], t.inputs["Vector"])
    return t


def mat(nome, arquivos, escala=1.0, tinta=None, metal=None, normal=1.0):
    """arquivos: dict cor/ao/rugosidade/normal/metalico → caminho."""
    m = bpy.data.materials.get(nome)
    if m:
        bpy.data.materials.remove(m)
    m = bpy.data.materials.new(nome)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes.get("Principled BSDF")
    coord = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (escala, escala, escala)
    nt.links.new(coord.outputs["UV"], mp.inputs["Vector"])
    cor = _img(nt, mp, arquivos.get("cor", ""), True)
    saida = cor.outputs["Color"]
    ao = _img(nt, mp, arquivos.get("ao", ""), False)
    if ao:
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs["Factor"].default_value = 0.8
        nt.links.new(saida, mx.inputs[6]); nt.links.new(ao.outputs["Color"], mx.inputs[7]); saida = mx.outputs[2]
    if tinta:
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs["Factor"].default_value = 1.0
        nt.links.new(saida, mx.inputs[6]); mx.inputs[7].default_value = (*tinta, 1); saida = mx.outputs[2]
    nt.links.new(saida, b.inputs["Base Color"])
    r = _img(nt, mp, arquivos.get("rugosidade", ""), False)
    if r:
        nt.links.new(r.outputs["Color"], b.inputs["Roughness"])
    n = _img(nt, mp, arquivos.get("normal", ""), False)
    if n:
        nm = nt.nodes.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = normal
        nt.links.new(n.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    mt = _img(nt, mp, arquivos.get("metalico", ""), False)
    if mt:
        nt.links.new(mt.outputs["Color"], b.inputs["Metallic"])
    elif metal is not None:
        b.inputs["Metallic"].default_value = metal
    return m


def cor_lisa(nome, cor, rug):
    m = bpy.data.materials.get(nome)
    if m:
        bpy.data.materials.remove(m)
    m = bpy.data.materials.new(nome)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*cor, 1)
    b.inputs["Roughness"].default_value = rug
    return m


def ph(tex):
    d = os.path.join(PH, tex)
    return {k: os.path.join(d, k + ".jpg") for k in ("cor", "ao", "rugosidade", "normal")}


def tg(pasta, pref):
    d = os.path.join(TG, pasta)
    return {"cor": os.path.join(d, pref + "_cor.jpg"), "ao": os.path.join(d, pref + "_ao.jpg"),
            "rugosidade": os.path.join(d, pref + "_rugosidade.jpg"), "normal": os.path.join(d, pref + "_normal.jpg"),
            "metalico": os.path.join(d, pref + "_metalico.jpg")}


# ------------------------------------------------------------------ malhas
def colecao(nome):
    c = bpy.data.collections.get(nome)
    if c:
        for o in list(c.all_objects):
            bpy.data.objects.remove(o, do_unlink=True)
    else:
        c = bpy.data.collections.new(nome)
        bpy.context.scene.collection.children.link(c)
    return c


def caixa(nome, col, x0, y0, z0, x1, y1, z1, m, chanfro=0.0, uv=1.0):
    """Caixa pelos cantos (mundo), UV por projeção cúbica em metros × uv."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x = x0 + (v.co.x + 0.5) * (x1 - x0)
        v.co.y = y0 + (v.co.y + 0.5) * (y1 - y0)
        v.co.z = z0 + (v.co.z + 0.5) * (z1 - z0)
    if chanfro > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=chanfro, segments=2, affect="EDGES")
    uvl = bm.loops.layers.uv.new()
    for f in bm.faces:
        nrm = f.normal
        ax = max(range(3), key=lambda i: abs(nrm[i]))
        for l in f.loops:
            c = l.vert.co
            u, v = (c.y, c.z) if ax == 0 else (c.x, c.z) if ax == 1 else (c.x, c.y)
            l[uvl].uv = (u * uv, v * uv)
    me = bpy.data.meshes.new(nome)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me)
    col.objects.link(o)
    me.materials.append(m)
    for p in me.polygons:
        p.use_smooth = chanfro > 0
    return o


def cilindro(nome, col, c, r, h, eixo, m, seg=16):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=h)
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); col.objects.link(o); me.materials.append(m)
    o.location = c
    if eixo == "x":
        o.rotation_euler = (0, math.pi / 2, 0)
    elif eixo == "y":
        o.rotation_euler = (math.pi / 2, 0, 0)
    for p in me.polygons:
        p.use_smooth = True
    return o


def alca(nome, col, c, r, esp, normal_x, m):
    """Alça em meio arco (torus cortado) presa na lateral do baú."""
    bm = bmesh.new()
    seg = 12
    for i in range(seg + 1):
        a = math.pi * i / seg
        for j in range(8):
            b = 2 * math.pi * j / 8
            px = math.cos(a) * (r + esp * math.cos(b))
            pz = -math.sin(a) * (r + esp * math.cos(b))
            py = esp * math.sin(b)
            bm.verts.new((px, py, pz))
    bm.verts.ensure_lookup_table()
    for i in range(seg):
        for j in range(8):
            a0 = i * 8 + j; a1 = i * 8 + (j + 1) % 8
            bm.faces.new((bm.verts[a0], bm.verts[a1], bm.verts[a1 + 8], bm.verts[a0 + 8]))
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); col.objects.link(o); me.materials.append(m)
    o.location = c
    # o arco fica no plano XZ; gira para ficar no plano YZ, saindo da lateral
    o.rotation_euler = (0, 0, math.pi / 2)
    for p in me.polygons:
        p.use_smooth = True
    return o


# ------------------------------------------------------------------ 1) só o quarto da criança
adulto = bpy.data.collections.get("Quarto_Adulto")
if adulto:
    for o in list(adulto.all_objects):
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(adulto)

m_madeira = mat("Bau_Madeira", ph("wood_table_worn"), escala=1.6, tinta=(0.86, 0.62, 0.42))
m_madeira_tampa = mat("Bau_Madeira_Tampa", ph("dark_wood"), escala=1.6, tinta=(0.95, 0.8, 0.65))
m_ferro = mat("Bau_Ferro", tg("metal", "metal"), escala=3.0, tinta=(0.32, 0.3, 0.28), metal=0.9)
m_latao = mat("Bau_Latao", tg("metal", "metal"), escala=3.0, tinta=(0.85, 0.66, 0.32), metal=1.0)

# ------------------------------------------------------------------ 2) baú (encostado na parede da frente, entre a porta e a cama)
bau = colecao("Bau_Casa")
X0, X1, Y0, Y1 = 0.88, 1.66, 0.04, 0.46    # 78 × 42 cm (cama começa em x 1,51 só a partir de y 0,54)
H, HT = 0.40, 0.08                          # corpo 40 cm + tampa 8 cm
caixa("Bau_Corpo", bau, X0, Y0, 0.0, X1, Y1, H, m_madeira, chanfro=0.008, uv=1.0)
caixa("Bau_Tampa", bau, X0 - 0.01, Y0 - 0.01, H + 0.002, X1 + 0.01, Y1 + 0.01, H + HT, m_madeira_tampa, chanfro=0.02, uv=1.0)
# frisos de madeira (tábuas) na frente: sulcos rasos para ler como baú de tábua
for i, z in enumerate((0.135, 0.27)):
    caixa(f"Bau_Friso{i}", bau, X0 + 0.02, Y1, z - 0.004, X1 - 0.02, Y1 + 0.004, z + 0.004, m_madeira_tampa)
# cantoneiras de ferro nas 4 quinas verticais do corpo
e = 0.004; L = 0.045
for i, (cx, cy) in enumerate(((X0, Y0), (X1, Y0), (X0, Y1), (X1, Y1))):
    sx = -1 if cx == X0 else 1; sy = -1 if cy == Y0 else 1
    caixa(f"Bau_Canto{i}a", bau, min(cx, cx + sx * e), min(cy - sy * L, cy), 0.01, max(cx, cx + sx * e), max(cy - sy * L, cy), H - 0.01, m_ferro)
    caixa(f"Bau_Canto{i}b", bau, min(cx - sx * L, cx), min(cy, cy + sy * e), 0.01, max(cx - sx * L, cx), max(cy, cy + sy * e), H - 0.01, m_ferro)
# cinta de ferro sobre a tampa (duas) descendo pela frente
for i, x in enumerate((X0 + 0.16, X1 - 0.16)):
    caixa(f"Bau_Cinta{i}", bau, x - 0.018, Y0 - 0.012, H + HT, x + 0.018, Y1 + 0.012, H + HT + e, m_ferro)
    caixa(f"Bau_CintaFrente{i}", bau, x - 0.018, Y1 + 0.01, H - 0.06, x + 0.018, Y1 + 0.01 + e, H + HT, m_ferro)
# ferrolho de latão no meio da frente
xm = (X0 + X1) / 2
caixa("Bau_Ferrolho", bau, xm - 0.035, Y1 + 0.01, H - 0.07, xm + 0.035, Y1 + 0.018, H + 0.03, m_latao, chanfro=0.002)
cilindro("Bau_Cadeado_Pino", bau, (xm, Y1 + 0.022, H - 0.035), 0.008, 0.012, "y", m_latao)
# alças nas laterais
alca("Bau_AlcaE", bau, (X0 - 0.012, (Y0 + Y1) / 2, H - 0.08), 0.06, 0.007, -1, m_ferro)
alca("Bau_AlcaD", bau, (X1 + 0.012, (Y0 + Y1) / 2, H - 0.08), 0.06, 0.007, 1, m_ferro)
for nm in ("Bau_AlcaE", "Bau_AlcaD"):
    o = bpy.data.objects[nm]
    o.rotation_euler = (math.pi / 2, 0, math.pi / 2)

# ------------------------------------------------------------------ 3) garagem atrás da parede da porta (x < 0)
gar = colecao("Garagem")
GX0, GX1, GY0, GY1, GH = -4.44, -0.12, 0.0, 3.6, 2.7   # 4,3 × 3,6 m por dentro (a parede da porta do quarto é a parede leste)
m_piso = mat("Garagem_Piso", tg("concreto", "concreto"), escala=0.5, tinta=(0.78, 0.78, 0.76))
m_parede = mat("Garagem_Parede", ph("painted_plaster_wall"), escala=0.5, tinta=(0.93, 0.9, 0.82))
m_teto = mat("Garagem_Teto", ph("painted_concrete"), escala=0.5, tinta=(0.95, 0.95, 0.93))
m_portao = cor_lisa("Garagem_Portao", (0.58, 0.6, 0.62), 0.38)
m_portao.node_tree.nodes.get("Principled BSDF").inputs["Metallic"].default_value = 0.85
m_prat = cor_lisa("Garagem_Prateleira", (0.16, 0.24, 0.32), 0.45)
m_prat.node_tree.nodes.get("Principled BSDF").inputs["Metallic"].default_value = 0.6
m_papelao = cor_lisa("Garagem_Papelao", (0.62, 0.46, 0.3), 0.85)
m_faixa = cor_lisa("Garagem_Faixa", (0.95, 0.75, 0.08), 0.7)

T = 0.12
caixa("Garagem_Piso", gar, GX0 - T, GY0 - T, -0.04, GX1, GY1 + T, 0.0, m_piso, uv=1.0)
caixa("Garagem_Teto", gar, GX0 - T, GY0 - T, GH, GX1, GY1 + T, GH + 0.06, m_teto)
caixa("Garagem_Parede_Frente", gar, GX0 - T, GY0 - T, 0, GX1, GY0, GH, m_parede)     # continua a parede da frente do quarto
caixa("Garagem_Parede_Fundo", gar, GX0 - T, GY1, 0, GX1, GY1 + T, GH, m_parede)
# parede do portão (oeste) com o vão de 2,6 × 2,3 m
PY0, PY1, PZ = 0.5, 3.1, 2.3
caixa("Garagem_Parede_Portao_A", gar, GX0 - T, GY0, 0, GX0, PY0, GH, m_parede)
caixa("Garagem_Parede_Portao_B", gar, GX0 - T, PY1, 0, GX0, GY1, GH, m_parede)
caixa("Garagem_Parede_Portao_Verga", gar, GX0 - T, PY0, PZ, GX0, PY1, GH, m_parede)
# portão de enrolar: lâminas onduladas de aço, fechado
n = int(PZ / 0.075)
for i in range(n):
    z = i * PZ / n
    caixa(f"Garagem_Portao_Lamina{i:02d}", gar, GX0 - T + 0.03, PY0, z + 0.004, GX0 - T + 0.05 + (0.012 if i % 2 else 0.0), PY1, z + PZ / n - 0.004, m_portao)
caixa("Garagem_Portao_Trilho_A", gar, GX0 - 0.02, PY0 - 0.05, 0, GX0 + 0.01, PY0, PZ, m_prat)
caixa("Garagem_Portao_Trilho_B", gar, GX0 - 0.02, PY1, 0, GX0 + 0.01, PY1 + 0.05, PZ, m_prat)
caixa("Garagem_Portao_Puxador", gar, GX0 + 0.0, (PY0 + PY1) / 2 - 0.15, 0.25, GX0 + 0.03, (PY0 + PY1) / 2 + 0.15, 0.28, m_prat)
# vaga da bike: faixa amarela no chão, perto do portão
for i, (a, b) in enumerate(((0.95, 1.0), (2.6, 2.65))):
    caixa(f"Garagem_Vaga_Faixa{i}", gar, GX0 + 0.3, a, 0.0, GX0 + 2.3, b, 0.003, m_faixa)
# prateleira de ferro no fundo, com caixas de papelão
PX0, PX1 = -2.9, -1.0
for i, z in enumerate((0.35, 0.95, 1.55)):
    caixa(f"Garagem_Prateleira_Tabua{i}", gar, PX0, GY1 - 0.42, z, PX1, GY1 - 0.02, z + 0.025, m_prat)
for i, (x, y) in enumerate(((PX0, GY1 - 0.42), (PX1 - 0.03, GY1 - 0.42), (PX0, GY1 - 0.05), (PX1 - 0.03, GY1 - 0.05))):
    caixa(f"Garagem_Prateleira_Pe{i}", gar, x, y, 0, x + 0.03, y + 0.03, 1.8, m_prat)
for i, (x0, z0, w, h) in enumerate(((-2.8, 0.375, 0.5, 0.3), (-2.2, 0.375, 0.45, 0.35), (-1.6, 0.975, 0.5, 0.28), (-2.75, 1.575, 0.4, 0.25))):
    caixa(f"Garagem_Caixa{i}", gar, x0, GY1 - 0.38, z0, x0 + w, GY1 - 0.06, z0 + h, m_papelao, chanfro=0.004)
# lâmpada tubular no teto
caixa("Garagem_Luminaria", gar, -2.9, 1.75, GH - 0.06, -1.6, 1.85, GH - 0.0, m_prat)
cilindro("Garagem_Lampada", gar, (-2.25, 1.8, GH - 0.075), 0.016, 1.2, "x", bpy.data.materials.get("Garagem_Teto"))

# luzes para o viewport (o Unity terá as dele)
for nome, pos, en in (("Luz_Garagem", (-2.25, 1.8, GH - 0.3), 250.0),):
    l = bpy.data.lights.get(nome) or bpy.data.lights.new(nome, "POINT")
    l.energy = en
    o = bpy.data.objects.get(nome) or bpy.data.objects.new(nome, l)
    if o.name not in gar.objects:
        gar.objects.link(o)
    o.location = pos

# ------------------------------------------------------------------ 4) conferidor: nada dentro de nada
bpy.context.view_layer.update()
def bb(o):
    pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return [min(p[i] for p in pts) for i in range(3)], [max(p[i] for p in pts) for i in range(3)]

def sobrepoe(a, b, folga=0.002):
    return all(a[0][i] < b[1][i] - folga and b[0][i] < a[1][i] - folga for i in range(3))

quarto = [o for o in bpy.data.collections["Quarto_Crianca"].all_objects if o.type == "MESH" and not o.name.startswith(("Piso", "Teto", "Rodape"))]
problemas = []
for o in bau.objects:
    if o.type != "MESH":
        continue
    for q in quarto:
        if sobrepoe(bb(o), bb(q)):
            problemas.append(f"{o.name} × {q.name}")
    if bb(o)[0][2] < -0.001:
        problemas.append(f"{o.name} abaixo do piso")
moveis = [o for o in gar.objects if o.type == "MESH" and o.name.startswith(("Garagem_Prateleira", "Garagem_Caixa"))]
paredes = [o for o in gar.objects if o.type == "MESH" and o.name.startswith(("Garagem_Parede", "Garagem_Portao_Lamina"))]
for o in moveis:
    for p in paredes + [bpy.data.objects["Parede_Porta"]]:
        if sobrepoe(bb(o), bb(p)):
            problemas.append(f"{o.name} × {p.name}")
caixas = [o for o in moveis if o.name.startswith("Garagem_Caixa")]
tabuas = [o for o in moveis if "Tabua" in o.name]
for c in caixas:
    for t in tabuas:
        if sobrepoe(bb(c), bb(t)):
            problemas.append(f"{c.name} × {t.name}")
print("CONFERIDOR:", "zero problemas" if not problemas else problemas)
if not problemas:
    bpy.ops.outliner.orphans_purge(do_recursive=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
    print("salvo", SAIDA)
