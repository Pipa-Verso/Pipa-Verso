# 19/10/2026: baú da loja (Reelo Pipas, "Baú comum") — pedido do Eduardo: um baú de verdade, bonito, não o do quarto.
# Baú de tesouro clássico: corpo de tábuas de madeira escura com junta entre as tábuas, tampa abaulada de aduelas,
# cintas e cantoneiras de ferro batido com rebites, alças de argola nas laterais, espelho de fechadura de latão com
# buraco de chave e lingueta. Tudo chanfrado (bevel), texturas PBR (madeira escura polyhaven, ferro e latão ambientCG).
# Medidas reais: 70 x 42 x 40 cm de corpo + tampa de 21 cm de raio. Roda pela fila (bl.sh), no Blender aberto na tela.
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
TEX = os.path.join(RAIZ, "Texturas gratuitas")
L, P, A = 0.70, 0.42, 0.40          # largura (x), profundidade (y), altura do corpo (z)
R = P / 2                           # raio da tampa
TABUAS = 4                          # tábuas horizontais por face
JUNTA = 0.004                       # vão entre tábuas
ESP = 0.022                         # espessura da tábua
COL = "Bau_Loja"

# ------------------------------------------------------------ limpeza
col = bpy.data.collections.get(COL)
if col:
    for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True)
else:
    col = bpy.data.collections.new(COL); bpy.context.scene.collection.children.link(col)
for o in list(bpy.context.scene.objects):
    if o.name in ("Cube", "Light", "Camera") and o.type in ("MESH",): bpy.data.objects.remove(o, do_unlink=True)


# ------------------------------------------------------------ materiais PBR
def img(p):
    p = os.path.join(TEX, p)
    i = bpy.data.images.get(os.path.basename(p) + "_bau")
    if i is None:
        i = bpy.data.images.load(p); i.name = os.path.basename(p) + "_bau"
    return i

def material(nome, cor, rug, nor, metal=None, tint=None, escala=1.0):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); bs = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bs.outputs[0], out.inputs[0])
    tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (escala, escala, escala)
    nt.links.new(tc.outputs["UV"], mp.inputs[0])
    def tex(p, nao_cor=True):
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = img(p)
        if nao_cor: t.image.colorspace_settings.name = "Non-Color"
        nt.links.new(mp.outputs[0], t.inputs[0]); return t
    c = tex(cor, False)
    if tint:
        mix = nt.nodes.new("ShaderNodeMixRGB"); mix.blend_type = "MULTIPLY"; mix.inputs[0].default_value = 1.0
        mix.inputs[2].default_value = (*tint, 1)
        nt.links.new(c.outputs[0], mix.inputs[1]); nt.links.new(mix.outputs[0], bs.inputs["Base Color"])
    else:
        nt.links.new(c.outputs[0], bs.inputs["Base Color"])
    nt.links.new(tex(rug).outputs[0], bs.inputs["Roughness"])
    nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tex(nor).outputs[0], nm.inputs["Color"]); nt.links.new(nm.outputs[0], bs.inputs["Normal"])
    if metal: nt.links.new(tex(metal).outputs[0], bs.inputs["Metallic"])
    return m

MADEIRA = material("Bau_Loja_Madeira", "polyhaven/dark_wood/cor.jpg", "polyhaven/dark_wood/rugosidade.jpg", "polyhaven/dark_wood/normal.jpg", escala=1.0)
FERRO = material("Bau_Loja_Ferro", "ambientcg/Metal032/Metal032_2K-JPG_Color.jpg", "ambientcg/Metal032/Metal032_2K-JPG_Roughness.jpg",
                 "ambientcg/Metal032/Metal032_2K-JPG_NormalGL.jpg", "ambientcg/Metal032/Metal032_2K-JPG_Metalness.jpg", tint=(0.46, 0.45, 0.44), escala=2.0)
LATAO = material("Bau_Loja_Latao", "ambientcg/Metal049A/Metal049A_2K-JPG_Color.jpg", "ambientcg/Metal049A/Metal049A_2K-JPG_Roughness.jpg",
                 "ambientcg/Metal049A/Metal049A_2K-JPG_NormalGL.jpg", "ambientcg/Metal049A/Metal049A_2K-JPG_Metalness.jpg", tint=(1.0, 0.74, 0.36), escala=3.0)
ESCURO = bpy.data.materials.get("Bau_Loja_Fundo") or bpy.data.materials.new("Bau_Loja_Fundo")
ESCURO.use_nodes = True; ESCURO.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.01, 0.01, 0.01, 1)
ESCURO.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.9


# ------------------------------------------------------------ peças
def novo(nome, malha, mat, bevel=0.0, seg=3):
    o = bpy.data.objects.new(nome, malha); col.objects.link(o)
    o.data.materials.append(mat)
    if bevel > 0:
        b = o.modifiers.new("chanfro", "BEVEL"); b.width = bevel; b.segments = seg; b.limit_method = "ANGLE"
        b.harden_normals = True
    o.data.shade_smooth() if hasattr(o.data, "shade_smooth") else None
    return o

def caixa(nome, centro, tam, mat, bevel=0.002, rot=None):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * tam[0], v.co.y * tam[1], v.co.z * tam[2]))
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = novo(nome, me, mat, bevel)
    o.location = centro
    if rot: o.rotation_euler = rot
    uv_caixa(o)
    return o

def uv_caixa(o):
    # projeção em caixa (cube project) com escala em metros: a textura não estica nas tábuas compridas
    me = o.data
    if not me.uv_layers: me.uv_layers.new()
    uv = me.uv_layers.active.data
    for p in me.polygons:
        n = p.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for li in p.loop_indices:
            v = me.vertices[me.loops[li].vertex_index].co
            w = o.matrix_world @ v if False else v
            a, b = [(w.y, w.z), (w.x, w.z), (w.x, w.y)][ax]
            uv[li].uv = (a * 1.6 + o.location.x * 0.37, b * 1.6 + o.location.z * 0.53)

def rebite(nome, pos, normal, r=0.0075, mat=None):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=r)
    for v in bm.verts: v.co.z = max(v.co.z, 0) * 0.55   # cabeça abaulada
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = novo(nome, me, mat or FERRO)
    for pol in o.data.polygons: pol.use_smooth = True
    o.location = pos
    o.rotation_euler = Vector((0, 0, 1)).rotation_difference(Vector(normal)).to_euler()
    return o

def arco_cinta(nome, x, largura, espessura, mat, raio_extra=0.0, ang0=0.0, ang1=math.pi, passos=40):
    # cinta curva sobre a tampa (meio cilindro em volta do eixo x), em y-z
    bm = bmesh.new()
    rin, rout = R + raio_extra, R + raio_extra + espessura
    anel = []
    for i in range(passos + 1):
        a = ang0 + (ang1 - ang0) * i / passos
        cy, cz = math.cos(a), math.sin(a)
        q = [bm.verts.new((x + dx, cy * rr, A + cz * rr)) for dx in (-largura / 2, largura / 2) for rr in (rin, rout)]
        anel.append(q)
    for i in range(passos):
        a, b = anel[i], anel[i + 1]
        for (p0, p1) in ((0, 1), (1, 3), (3, 2), (2, 0)):
            bm.faces.new((a[p0], a[p1], b[p1], b[p0]))
    bm.faces.new((anel[0][0], anel[0][2], anel[0][3], anel[0][1])); bm.faces.new((anel[-1][0], anel[-1][1], anel[-1][3], anel[-1][2]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = novo(nome, me, mat, bevel=0.0012, seg=2)
    for pol in o.data.polygons: pol.use_smooth = True
    uv_caixa(o)
    return o


partes = []
# ---- corpo: 4 faces de tábuas horizontais + fundo
h = (A - JUNTA * (TABUAS - 1)) / TABUAS
for i in range(TABUAS):
    z = h / 2 + i * (h + JUNTA)
    partes.append(caixa(f"Tabua_frente_{i}", (0, -P / 2 + ESP / 2, z), (L, ESP, h), MADEIRA, 0.003))
    partes.append(caixa(f"Tabua_tras_{i}", (0, P / 2 - ESP / 2, z), (L, ESP, h), MADEIRA, 0.003))
    partes.append(caixa(f"Tabua_esq_{i}", (-L / 2 + ESP / 2, 0, z), (ESP, P - 2 * ESP, h), MADEIRA, 0.003))
    partes.append(caixa(f"Tabua_dir_{i}", (L / 2 - ESP / 2, 0, z), (ESP, P - 2 * ESP, h), MADEIRA, 0.003))
partes.append(caixa("Fundo", (0, 0, ESP / 2), (L - 2 * ESP, P - 2 * ESP, ESP), MADEIRA, 0.002))
partes.append(caixa("Interior_escuro", (0, 0, A - 0.01), (L - 2 * ESP - 0.002, P - 2 * ESP - 0.002, 0.004), ESCURO, 0))

# ---- tampa: aduelas (tábuas compridas em x) em volta do meio cilindro + tampos laterais
ADUELAS = 7
for i in range(ADUELAS):
    a0, a1 = math.pi * i / ADUELAS, math.pi * (i + 1) / ADUELAS
    am = (a0 + a1) / 2
    corda = 2 * R * math.sin((a1 - a0) / 2) - JUNTA
    c = Vector((0, math.cos(am) * (R - ESP / 2), A + math.sin(am) * (R - ESP / 2)))
    o = caixa(f"Aduela_{i}", c, (L, corda, ESP), MADEIRA, 0.003)
    o.rotation_euler = (am - math.pi / 2, 0, 0)
    partes.append(o)
for lado, nome in ((-1, "esq"), (1, "dir")):
    bm = bmesh.new()
    vs = [bm.verts.new((0, math.cos(math.pi * k / 24) * (R - 0.004), math.sin(math.pi * k / 24) * (R - 0.004))) for k in range(25)]
    bm.faces.new(vs)
    ext = bmesh.ops.extrude_face_region(bm, geom=list(bm.faces))
    for v in ext["geom"]:
        if isinstance(v, bmesh.types.BMVert): v.co.x += ESP
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("Tampo_" + nome); bm.to_mesh(me); bm.free()
    o = novo("Tampo_" + nome, me, MADEIRA, 0.003); uv_caixa(o)
    o.location = (lado * (L / 2) - (ESP if lado > 0 else 0), 0, A)
    partes.append(o)

# ---- ferragens
FE = 0.004     # espessura da chapa
# cintas verticais no corpo (frente, trás, embaixo) e sobre a tampa, a 1/4 de cada ponta
for k, x in enumerate((-L * 0.30, L * 0.30)):
    partes.append(caixa(f"Cinta_frente_{k}", (x, -P / 2 - FE / 2, A / 2), (0.05, FE, A), FERRO, 0.0012))
    partes.append(caixa(f"Cinta_tras_{k}", (x, P / 2 + FE / 2, A / 2), (0.05, FE, A), FERRO, 0.0012))
    partes.append(caixa(f"Cinta_fundo_{k}", (x, 0, -FE / 2), (0.05, P + 2 * FE, FE), FERRO, 0.0012))
    partes.append(arco_cinta(f"Cinta_tampa_{k}", x, 0.05, FE, FERRO))
    for z in (0.04, A * 0.5, A - 0.04):
        partes.append(rebite(f"Rebite_f{k}_{z:.2f}", (x, -P / 2 - FE, z), (0, -1, 0)))
        partes.append(rebite(f"Rebite_t{k}_{z:.2f}", (x, P / 2 + FE, z), (0, 1, 0)))
    for a in (0.25, 0.5, 0.75):
        aa = math.pi * a; n = Vector((0, math.cos(aa), math.sin(aa)))
        partes.append(rebite(f"Rebite_tampa{k}_{a}", Vector((x, 0, A)) + n * (R + FE), n))
# friso de ferro na borda da tampa e na boca do corpo (frente e trás)
for y, s in ((-P / 2 - FE / 2, -1), (P / 2 + FE / 2, 1)):
    partes.append(caixa(f"Friso_corpo_{'f' if s < 0 else 't'}", (0, y, A - 0.018), (L + 0.004, FE, 0.026), FERRO, 0.001))
    partes.append(caixa(f"Friso_tampa_{'f' if s < 0 else 't'}", (0, y, A + 0.016), (L + 0.004, FE, 0.024), FERRO, 0.001))
# cantoneiras nas 4 arestas verticais (duas chapas em L) com rebites
for sx in (-1, 1):
    for sy in (-1, 1):
        cx, cy = sx * (L / 2 + FE / 2), sy * (P / 2 + FE / 2)
        partes.append(caixa(f"Canto_{sx}_{sy}_a", (sx * (L / 2 - 0.03), cy, A / 2), (0.06, FE, A + 0.002), FERRO, 0.0012))
        partes.append(caixa(f"Canto_{sx}_{sy}_b", (cx, sy * (P / 2 - 0.03), A / 2), (FE, 0.06, A + 0.002), FERRO, 0.0012))
        for z in (0.035, A - 0.035):
            partes.append(rebite(f"Rebite_c{sx}{sy}_{z:.2f}", (sx * (L / 2 - 0.03), sy * (P / 2 + FE), z), (0, sy, 0)))
# alças de argola nas laterais
for sx in (-1, 1):
    x = sx * (L / 2 + FE)
    partes.append(caixa(f"Alca_chapa_{sx}", (x, 0, A * 0.62), (FE, 0.09, 0.05), FERRO, 0.0012))
    bpy.ops.mesh.primitive_torus_add(major_radius=0.045, minor_radius=0.0065, major_segments=40, minor_segments=12,
                                     location=(x + sx * 0.012, 0, A * 0.62 - 0.04), rotation=(0, math.pi / 2, 0))
    t = bpy.context.active_object; t.name = f"Alca_argola_{sx}"
    for c in t.users_collection: c.objects.unlink(t)
    col.objects.link(t); t.data.materials.append(FERRO); t.data.shade_smooth() if hasattr(t.data, "shade_smooth") else None
    t.scale = (1, 1.25, 0.8); partes.append(t)
    for dy in (-0.032, 0.032): partes.append(rebite(f"Rebite_alca{sx}_{dy}", (x + sx * FE * 0.5, dy, A * 0.62), (sx, 0, 0)))
# fechadura: espelho de latão no corpo, buraco de chave, lingueta descendo da tampa
partes.append(caixa("Fechadura_espelho", (0, -P / 2 - FE - 0.003, A - 0.06), (0.09, 0.006, 0.11), LATAO, 0.0025))
partes.append(caixa("Fechadura_buraco", (0, -P / 2 - FE - 0.0065, A - 0.07), (0.009, 0.002, 0.026), ESCURO, 0.0005))
bpy.ops.mesh.primitive_cylinder_add(radius=0.009, depth=0.002, vertices=24, location=(0, -P / 2 - FE - 0.0066, A - 0.055), rotation=(math.pi / 2, 0, 0))
t = bpy.context.active_object; t.name = "Fechadura_buraco_redondo"
for c in t.users_collection: c.objects.unlink(t)
col.objects.link(t); t.data.materials.append(ESCURO); partes.append(t)
partes.append(caixa("Lingueta", (0, -P / 2 - FE - 0.007, A + 0.005), (0.05, 0.005, 0.07), LATAO, 0.002))
for dx in (-0.032, 0.032):
    for dz in (-0.045, 0.045): partes.append(rebite(f"Rebite_fech_{dx}_{dz}", (dx, -P / 2 - FE - 0.006, A - 0.06 + dz), (0, -1, 0), 0.004, LATAO))
# cantoneiras de latão nas 4 pontas da tampa (o brilho de baú de tesouro)
for sx in (-1, 1):
    for sy in (-1, 1):
        partes.append(caixa(f"Canto_tampa_{sx}_{sy}_a", (sx * (L / 2 - 0.025), sy * (P / 2 + FE + 0.001), A + 0.03), (0.05, FE, 0.06), LATAO, 0.0015))
        partes.append(caixa(f"Canto_tampa_{sx}_{sy}_b", (sx * (L / 2 + FE + 0.001), sy * (P / 2 - 0.025), A + 0.03), (FE, 0.05, 0.06), LATAO, 0.0015))
        partes.append(rebite(f"Rebite_ct{sx}{sy}", (sx * (L / 2 - 0.025), sy * (P / 2 + FE * 2 + 0.001), A + 0.03), (0, sy, 0), 0.006, LATAO))
# pés de ferro
for sx in (-1, 1):
    for sy in (-1, 1):
        partes.append(caixa(f"Pe_{sx}_{sy}", (sx * (L / 2 - 0.04), sy * (P / 2 - 0.04), -0.012), (0.07, 0.07, 0.02), FERRO, 0.004))

# ---- tudo em cima do chão (z = 0 no pé), centrado
for o in partes: o.location.z += 0.022
print("peças:", len(partes))

# ---- vista para aprovar: viewport em Material Preview, de 3/4 pela frente
for a in bpy.context.window_manager.windows[0].screen.areas:
    if a.type == "VIEW_3D":
        s3 = a.spaces[0]; s3.shading.type = "MATERIAL"; s3.overlay.show_overlays = False
        r3 = s3.region_3d; r3.view_perspective = "PERSP"
        r3.view_location = Vector((0, 0, 0.34)); r3.view_distance = 1.8
        r3.view_rotation = (Vector((0.5, -0.78, 0.38)).normalized()).to_track_quat("Z", "Y")
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAIZ, "cenarios", "Lojas", "Bau_Loja.blend"))
print("salvo")
