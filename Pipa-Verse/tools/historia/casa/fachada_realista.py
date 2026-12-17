# 16/10/2026 — Eduardo: "ta muito low poly essa fachada, deixe mais realista". Roda depois de fachada_garagem.py.
#  - paredes: reboco PBR (Poly Haven beige_wall_001, CC0) no mesmo laranja de antes; laje: reboco branco
#  - pedras de revestimento: Poly Haven stone_wall (CC0) + chanfro de verdade nas quinas
#  - telhado da parte oeste: telha cerâmica PBR (clay_roof_tiles_02) + fileira de telhas capa-canal modeladas no beiral
#  - portão de enrolar com perfil ondulado de verdade (senoide), guias em U e caixa do rolo atrás da verga
#  - calha + condutor de PVC, caixa do relógio de luz com eletroduto até o ramal, placa com o número 131
# UV por projeção no mundo (metros), para a textura ter o mesmo tamanho em todas as peças. Conferidor no fim.
import bpy, bmesh, math, os
from mathutils import Vector

PH = r"D:\Pipa Verse\Pipa-Verse\Texturas gratuitas\polyhaven"
SAIDA = r"D:\Pipa Verse\Pipa-Verse\cenarios\casa_jogador\Fachada_G131.blend"
O = bpy.data.objects
VX0, VX1, VZ1, FRENTE = -40.82, -38.55, 2.10, 54.85


def srgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def mat_ph(nome, tex, escala, tinta=None, normal=1.0, metal=None, rug_mult=1.0, sobrepor=None, pasta=None, pref=""):
    m = bpy.data.materials.get(nome)
    if m: bpy.data.materials.remove(m)
    m = bpy.data.materials.new(nome); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes.get("Principled BSDF")
    mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (escala, escala, escala)
    nt.links.new(nt.nodes.new("ShaderNodeTexCoord").outputs["UV"], mp.inputs["Vector"])
    def img(n, corr):
        p = os.path.join(pasta or os.path.join(PH, tex), pref + n + ".jpg")
        if not os.path.exists(p): return None
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(p, check_existing=True)
        if not corr: t.image.colorspace_settings.name = "Non-Color"
        nt.links.new(mp.outputs["Vector"], t.inputs["Vector"]); return t
    cor, ao = img("cor", True), img("ao", False)
    s = cor.outputs["Color"]
    if ao:
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs["Factor"].default_value = 0.85
        nt.links.new(s, mx.inputs[6]); nt.links.new(ao.outputs["Color"], mx.inputs[7]); s = mx.outputs[2]
    if tinta:
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs["Factor"].default_value = 1.0
        nt.links.new(s, mx.inputs[6]); mx.inputs[7].default_value = (*tinta, 1); s = mx.outputs[2]
    if sobrepor:
        # cor da tinta da parede como base e a textura só por cima (relevo/desgaste), sem escurecer o tom
        cor_base, forca = sobrepor
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "OVERLAY"; mx.inputs["Factor"].default_value = forca
        mx.inputs[6].default_value = (*cor_base, 1); nt.links.new(s, mx.inputs[7]); s = mx.outputs[2]
    nt.links.new(s, b.inputs["Base Color"])
    r = img("rugosidade", False)
    if r: nt.links.new(r.outputs["Color"], b.inputs["Roughness"])
    n = img("normal", False)
    if n:
        nm = nt.nodes.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = normal
        nt.links.new(n.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    if metal is not None: b.inputs["Metallic"].default_value = metal
    return m


def cor(nome, c, rug, metal=0.0):
    m = bpy.data.materials.get(nome)
    if m: bpy.data.materials.remove(m)   # recria: um material antigo com textura ligada ignoraria a cor
    m = bpy.data.materials.new(nome); m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*c, 1); b.inputs["Roughness"].default_value = rug; b.inputs["Metallic"].default_value = metal
    return m


def uv_mundo(o):
    """UV em metros pela face dominante (x/y/z do mundo)."""
    mw = o.matrix_world
    bm = bmesh.new(); bm.from_mesh(o.data)
    uvl = bm.loops.layers.uv.verify()
    for f in bm.faces:
        nw = (mw.to_3x3() @ f.normal)
        ax = max(range(3), key=lambda i: abs(nw[i]))
        for l in f.loops:
            c = mw @ l.vert.co
            l[uvl].uv = (c.y, c.z) if ax == 0 else (c.x, c.z) if ax == 1 else (c.x, c.y)
    bm.to_mesh(o.data); bm.free()


def trocar_material(o, m):
    o.data.materials.clear(); o.data.materials.append(m)
    for p in o.data.polygons: p.material_index = 0


def aplicar_mod(o, md):
    bpy.context.view_layer.objects.active = o
    with bpy.context.temp_override(object=o, active_object=o):
        bpy.ops.object.modifier_apply(modifier=md.name)


def caixa(nome, col, x0, y0, z0, x1, y1, z1, m, chanfro=0.0):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((x0 + (v.co.x + 0.5) * (x1 - x0), y0 + (v.co.y + 0.5) * (y1 - y0), z0 + (v.co.z + 0.5) * (z1 - z0)))
    if chanfro > 0: bmesh.ops.bevel(bm, geom=list(bm.edges), offset=chanfro, segments=2, affect="EDGES")
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); col.objects.link(o); me.materials.append(m)
    for p in me.polygons: p.use_smooth = chanfro > 0
    uv_mundo(o)
    return o


def tubo(nome, col, a, b, r, m, seg=12):
    a, b = Vector(a), Vector(b); d = b - a
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=d.length)
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); col.objects.link(o); me.materials.append(m)
    o.location = (a + b) / 2; o.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    for p in me.polygons: p.use_smooth = True
    return o


def bb(o):
    pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return [min(p[i] for p in pts) for i in range(3)], [max(p[i] for p in pts) for i in range(3)]


det = bpy.data.collections.get("Detalhes_Fachada") or bpy.data.collections.new("Detalhes_Fachada")
if det.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(det)
for o in list(det.objects): bpy.data.objects.remove(o, do_unlink=True)

# ---------------- 0) "Marcas": manchas que no Blender/Unity viram faixas cinza opacas — saem (o PBR já traz o desgaste)
if O.get("Casa_G131_Marcas"): bpy.data.objects.remove(O["Casa_G131_Marcas"], do_unlink=True)

# ---------------- 1) materiais realistas nas peças da casa
laranja = srgb("f2b066")
# 16/10/2026 (Eduardo): "A textura da parede laranjada quero de tijolo" — tijolo aparente (Texturas gratuitas/tijolo);
# a imagem tem ~21 fiadas de 7,5 cm (tijolo + argamassa) ≈ 1,6 m → escala 1/1,6 por metro
TIJOLO = os.path.join(os.path.dirname(PH), "tijolo")
m_reboco = mat_ph("Fachada_Tijolo", None, 1 / 1.6, normal=1.2, pasta=TIJOLO, pref="tijolo_")
m_laje = mat_ph("Fachada_Laje", "beige_wall_001", 0.5, normal=0.6, sobrepor=(srgb("e9e6df"), 0.5))
m_pedra = mat_ph("Fachada_Pedra", "stone_wall", 1.1, tinta=(1.0, 0.95, 0.85), normal=1.3)
m_telha = mat_ph("Fachada_Telha", "clay_roof_tiles_02", 0.7, normal=1.2)
for n, m in (("Casa_G131_Paredes_fcb554", m_reboco), ("Casa_G131_Tijolo", m_reboco), ("Casa_G131_Laje", m_laje), ("Casa_G131_Telhado", m_telha)):
    o = O.get(n)
    if o: trocar_material(o, m); uv_mundo(o)
p = O["Casa_G131_Pedras"]
if not p.get("chanfrado"):
    md = p.modifiers.new("chanfro", "BEVEL"); md.width = 0.018; md.segments = 3; md.limit_method = "ANGLE"; md.angle_limit = math.radians(40)
    aplicar_mod(p, md); p["chanfrado"] = True
trocar_material(p, m_pedra); uv_mundo(p)
for poly in p.data.polygons: poly.use_smooth = True

# ---------------- 2) telhas capa-canal no beiral da parte oeste (a telha plana vira telhado de verdade na borda)
tel = O["Casa_G131_Telhado"]; tmn, tmx = bb(tel)
m_telha_peca = mat_ph("Fachada_Telha_Peca", "clay_roof_tiles_02", 2.0, tinta=(0.95, 0.75, 0.62), normal=0.8)
R = 0.075; passo = 2 * R * 1.05
x = tmn[0] + R
i = 0
while x < tmx[0] - R * 0.5:
    # canal (côncava, embaixo) e capa (convexa, em cima) alternadas, 45 cm saindo da borda
    capa = i % 2 == 1
    bm = bmesh.new()
    ang0, ang1 = (0.0, math.pi) if capa else (math.pi, 2 * math.pi)
    seg = 8
    for j in range(seg + 1):
        a = ang0 + (ang1 - ang0) * j / seg
        for y in (0.0, 0.45):
            bm.verts.new((math.cos(a) * R, y, math.sin(a) * R * 0.75))
    bm.verts.ensure_lookup_table()
    for j in range(seg):
        bm.faces.new((bm.verts[2 * j], bm.verts[2 * j + 2], bm.verts[2 * j + 3], bm.verts[2 * j + 1]))
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.012)
    me = bpy.data.meshes.new(f"Telha_Beiral{i:02d}"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(me.name, me); det.objects.link(o); me.materials.append(m_telha_peca)
    o.location = (x, tmx[1] - 0.45, tmx[2] + (0.035 if capa else 0.0)); o.rotation_euler = (math.radians(-12), 0, 0)
    for poly in me.polygons: poly.use_smooth = True
    uv_mundo(o)
    x += passo / 2; i += 1

# ---------------- 3) portão ondulado (substitui as lâminas retas)
portao = bpy.data.collections["Portao_Garagem"]
for o in list(portao.objects):
    if o.name.startswith(("Portao_Lamina", "Portao_Ondulado", "Portao_Guia")): bpy.data.objects.remove(o, do_unlink=True)
gal = cor("Portao_Aco", (0.6, 0.62, 0.64), 0.35, 0.8)   # aço galvanizado liso: a ondulação é geometria
Y0 = FRENTE - 0.30
bm = bmesh.new()
nz = int(VZ1 / 0.0125)
xa, xb = VX0 + 0.04, VX1 - 0.04
for k in range(nz + 1):
    z = k * VZ1 / nz
    y = Y0 + 0.012 * math.sin(2 * math.pi * z / 0.075)
    bm.verts.new((xa, y, z)); bm.verts.new((xb, y, z))
bm.verts.ensure_lookup_table()
for k in range(nz):
    bm.faces.new((bm.verts[2 * k], bm.verts[2 * k + 1], bm.verts[2 * k + 3], bm.verts[2 * k + 2]))
bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.0015)
me = bpy.data.meshes.new("Portao_Ondulado"); bm.to_mesh(me); bm.free()
po = bpy.data.objects.new("Portao_Ondulado", me); portao.objects.link(po); me.materials.append(gal)
for poly in me.polygons: poly.use_smooth = True
uv_mundo(po)
# guias em U (abas + fundo) no lugar das barras retas
trilho = bpy.data.materials["Portao_Trilho"]
for nome, xg, s in (("E", VX0, 1), ("D", VX1, -1)):
    for o in [o for o in portao.objects if o.name == f"Portao_Trilho_{nome}"]: bpy.data.objects.remove(o, do_unlink=True)
    caixa(f"Portao_Guia_{nome}_fundo", portao, min(xg, xg + s * 0.012), Y0 - 0.03, 0, max(xg, xg + s * 0.012), Y0 + 0.04, VZ1, trilho)
    caixa(f"Portao_Guia_{nome}_aba1", portao, min(xg, xg + s * 0.045), Y0 - 0.03, 0, max(xg, xg + s * 0.045), Y0 - 0.024, VZ1, trilho)
    caixa(f"Portao_Guia_{nome}_aba2", portao, min(xg, xg + s * 0.045), Y0 + 0.034, 0, max(xg, xg + s * 0.045), Y0 + 0.04, VZ1, trilho)

# ---------------- 4) calha + condutor de PVC (parte oeste) e caixa do relógio de luz (parte leste, ligada ao ramal)
pvc = cor("PVC_Cinza", (0.55, 0.56, 0.56), 0.5)
yc = tmx[1] + 0.07; zc = tmx[2] - 0.02
bm = bmesh.new()
for j in range(9):
    a = math.pi + math.pi * j / 8
    for xx in (tmn[0] - 0.02, tmx[0] + 0.02):
        bm.verts.new((xx, math.cos(a) * 0.06, math.sin(a) * 0.06))
bm.verts.ensure_lookup_table()
for j in range(8):
    bm.faces.new((bm.verts[2 * j], bm.verts[2 * j + 1], bm.verts[2 * j + 3], bm.verts[2 * j + 2]))
bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.004)
me = bpy.data.meshes.new("Calha"); bm.to_mesh(me); bm.free()
ca = bpy.data.objects.new("Calha", me); det.objects.link(ca); me.materials.append(pvc); ca.location = (0, yc, zc)
for poly in me.polygons: poly.use_smooth = True
xcond = tmn[0] + 0.12
tubo("Condutor", det, (xcond, yc, zc - 0.05), (xcond, yc, 0.05), 0.035, pvc)
tubo("Condutor_Saida", det, (xcond, yc, 0.08), (xcond, yc + 0.22, 0.02), 0.035, pvc)
# relógio de luz: caixa padrão (cinza) com visor, perto do ramal que chega em x −32,05
cinza = cor("Medidor_Caixa", (0.68, 0.68, 0.66), 0.55)
visor = cor("Medidor_Visor", (0.15, 0.18, 0.2), 0.05)
xr = -31.55; yr = 54.66   # entre a Janela_01 (termina em x −31,96) e a quina da casa
caixa("Medidor_Caixa", det, xr - 0.16, yr, 1.30, xr + 0.16, yr + 0.15, 1.75, cinza, chanfro=0.01)
caixa("Medidor_Visor", det, xr - 0.08, yr + 0.15, 1.56, xr + 0.08, yr + 0.155, 1.66, visor)
tubo("Eletroduto", det, (xr, yr + 0.07, 1.75), (xr, yr + 0.07, 2.95), 0.016, pvc)
tubo("Eletroduto_Ramal", det, (xr, yr + 0.07, 2.95), (-32.05, 54.72, 3.0), 0.016, pvc)
# placa com o número 131 (azul com número branco, ao lado da Porta_03)
azul = cor("Placa_Azul", (0.05, 0.16, 0.45), 0.4)
branco = cor("Placa_Branco", (0.92, 0.92, 0.9), 0.4)
porta3 = bb(O["Casa_G131_Porta_03"])
xp = porta3[1][0] + 0.32
caixa("Placa_Numero", det, xp - 0.14, 54.66, 1.75, xp + 0.14, 54.68, 1.92, azul, chanfro=0.004)
bpy.ops.object.text_add(location=(xp, 54.685, 1.835), rotation=(math.radians(90), 0, math.radians(180)))   # de frente para a rua (+y)
t = bpy.context.object; t.data.body = "131"; t.data.align_x = "CENTER"; t.data.align_y = "CENTER"; t.data.size = 0.12; t.data.extrude = 0.003
t.name = "Placa_Numero_Texto"
for c in t.users_collection: c.objects.unlink(t)
det.objects.link(t)
with bpy.context.temp_override(object=t, active_object=t, selected_objects=[t], selected_editable_objects=[t]):
    bpy.ops.object.convert(target="MESH")
t.data.materials.clear(); t.data.materials.append(branco)

# ---------------- 5) conferidor
bpy.context.view_layer.update()
def sobrepoe(a, b, f=0.002): return all(a[0][i] < b[1][i] - f and b[0][i] < a[1][i] - f for i in range(3))
fixos = [O[n] for n in ("Casa_G131_Janela_01", "Casa_G131_Janela_02", "Casa_G131_Porta_03") if O.get(n)]   # Vidros: caixa cobre a fachada toda
problemas = []
for o in list(det.objects) + list(portao.objects):
    if o.type != "MESH": continue
    for q in fixos:
        if sobrepoe(bb(o), bb(q)): problemas.append(f"{o.name} × {q.name}")
a = bb(po)
if a[0][0] < VX0 - 1e-3 or a[1][0] > VX1 + 1e-3 or a[1][2] > VZ1 + 1e-3: problemas.append("portão fora do vão")
print("telhas no beiral:", i, "| CONFERIDOR:", "zero problemas" if not problemas else problemas)
if not problemas:
    bpy.ops.outliner.orphans_purge(do_recursive=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
    print("salvo")
