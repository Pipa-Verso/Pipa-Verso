# Cabine do motorista do ônibus Caio Apache Vip (06/10/2026): o modelo veio sem banco, volante, pedais e câmbio.
# Medidas de ônibus urbano brasileiro (motorista à esquerda, na frente): plataforma +0,20 m sobre o piso, banco com
# pedestal (assento a 0,45 m da plataforma), volante de 0,50 m quase deitado (plano a 30° da horizontal), coluna até o
# painel, painel de instrumentos, 3 pedais de assoalho (acelerador, freio, embreagem) e alavanca de câmbio à direita.
# Coordenadas no referencial LOCAL da raiz Veiculo_Onibus (frente +Y, motorista em -X). Serve para os dois arquivos:
# motorista_genies.blend (coleção Mot_Onibus) e carros_animados.blend (coleção Onibus). Objetos "Onibus_Cab_*".
import bpy, bmesh, math
from mathutils import Vector, Matrix
col = bpy.data.collections.get("Mot_Onibus") or bpy.data.collections["Onibus"]
raiz = next(o for o in col.objects if o.name.startswith("Veiculo_"))
for o in [o for o in col.objects if o.name.startswith(("Onibus_Cab_", "Onibus_Volante", "Onibus_Pedal", "Onibus_Alavanca"))]: bpy.data.objects.remove(o)
PISO = 1.02
def mat(nome, cor, rug=0.6, metal=0.0):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug
    b.inputs["Metallic"].default_value = metal; m.diffuse_color = (*cor, 1); return m
M_PLAST = mat("Cab_Plastico", (0.06, 0.065, 0.07), 0.55); M_TEC = mat("Cab_Tecido_banco", (0.11, 0.12, 0.16), 0.9)
M_MET = mat("Cab_Metal", (0.45, 0.46, 0.48), 0.35, 0.8); M_BORR = mat("Cab_Borracha", (0.03, 0.03, 0.03), 0.8)
M_PISO = mat("Cab_Piso", (0.16, 0.16, 0.17), 0.85)
def objeto(nome, bm, mats, pivo=(0, 0, 0)):
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(nome, me); col.objects.link(ob); ob.parent = raiz; ob.matrix_parent_inverse = Matrix.Identity(4)
    ob.location = Vector(pivo); return ob
def caixa(bm, c, s, mi=0, rot=None, pivo=(0, 0, 0)):
    vs = bmesh.ops.create_cube(bm, size=1.0)["verts"]
    M = Matrix.Translation(Vector(c) - Vector(pivo)) @ (rot.to_4x4() if rot else Matrix()) @ Matrix.Diagonal((*s, 1))
    bmesh.ops.transform(bm, matrix=M, verts=vs)
    for f in {f for v in vs for f in v.link_faces}: f.material_index = mi
def cil(bm, c, r, h, eixo, mi=0, seg=16, pivo=(0, 0, 0), r2=None):
    vs = bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)["verts"]
    R = Vector(eixo).normalized().to_track_quat('Z', 'Y').to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(c) - Vector(pivo)) @ R, verts=vs)
    for f in {f for v in vs for f in v.link_faces}: f.material_index = mi
X = -0.83                                                       # linha do motorista
PLAT = PISO + 0.20
# ---- plataforma e painel
bm = bmesh.new()
caixa(bm, (X, 4.275, PISO + 0.10), (0.70, 1.35, 0.20), 0)                     # plataforma (até a parede da frente, 4,95)
caixa(bm, (X + 0.02, 4.82, PLAT + 0.47), (0.78, 0.20, 0.30), 1)               # painel alto: vão para os pés embaixo
caixa(bm, (X + 0.02, 4.74, PLAT + 0.63), (0.78, 0.36, 0.05), 1, Matrix.Rotation(math.radians(-12), 3, 'X'))   # tampa inclinada
caixa(bm, (X + 0.02, 4.66, PLAT + 0.58), (0.30, 0.04, 0.16), 1, Matrix.Rotation(math.radians(25), 3, 'X'))    # mostrador
caixa(bm, (X + 0.02, 4.92, PLAT + 0.16), (0.70, 0.04, 0.36), 1, Matrix.Rotation(math.radians(30), 3, 'X'))    # tábua dos pés (inclinada)
objeto("Onibus_Cab_Painel", bm, [M_PISO, M_PLAST])
# ---- banco (assento a 0,45 m da plataforma; encosto 15° para trás)
bm = bmesh.new(); ASS = PLAT + 0.45
cil(bm, (X, 3.90, PLAT + 0.17), 0.05, 0.34, (0, 0, 1), 1, 12)                # pedestal
caixa(bm, (X, 3.90, PLAT + 0.34), (0.40, 0.40, 0.04), 1)                     # base
caixa(bm, (X, 3.90, ASS - 0.05), (0.50, 0.50, 0.10), 0)                      # assento
enc = Matrix.Rotation(math.radians(-15), 3, 'X')
caixa(bm, Vector((X, 3.64, ASS + 0.30)) + enc @ Vector((0, 0, 0)), (0.50, 0.10, 0.62), 0, enc)    # encosto
caixa(bm, Vector((X, 3.56, ASS + 0.67)), (0.30, 0.09, 0.20), 0, enc)         # apoio de cabeça
objeto("Onibus_Cab_Banco", bm, [M_TEC, M_PLAST])
# ---- volante: aro 0,50 m, plano a 30° da horizontal (normal virada para o motorista e para cima), cubo, 3 raios, coluna
CV = Vector((X, 4.42, PLAT + 0.85)); N = Matrix.Rotation(math.radians(-60), 3, 'X') @ Vector((0, 0, 1))   # normal: cima e para trás
bm = bmesh.new()
vs = bmesh.ops.create_circle(bm, cap_ends=False, segments=48, radius=0.25)["verts"]
R = N.to_track_quat('Z', 'Y').to_matrix().to_4x4()
bmesh.ops.transform(bm, matrix=Matrix.Translation(CV) @ R, verts=vs)
geo = bmesh.ops.extrude_edge_only(bm, edges=list({e for v in vs for e in v.link_edges}))
# tubo do aro: varre um círculo de 1,8 cm (faz por anéis)
bm.free(); bm = bmesh.new()
n1, n2, R1, R2 = 48, 10, 0.25, 0.018
U1 = (R @ Vector((1, 0, 0, 0))).to_3d(); U2 = (R @ Vector((0, 1, 0, 0))).to_3d(); NN = N.normalized()
aneis = []
for i in range(n1):
    a = 2 * math.pi * i / n1; dirr = U1 * math.cos(a) + U2 * math.sin(a); c0 = CV + dirr * R1
    aneis.append([bm.verts.new(c0 + (dirr * math.cos(2 * math.pi * j / n2) + NN * math.sin(2 * math.pi * j / n2)) * R2) for j in range(n2)])
for i in range(n1):
    for j in range(n2):
        f = bm.faces.new((aneis[i][j], aneis[(i + 1) % n1][j], aneis[(i + 1) % n1][(j + 1) % n2], aneis[i][(j + 1) % n2])); f.material_index = 0
cil(bm, CV - NN * 0.02, 0.06, 0.06, NN, 0, 16)                                # cubo
for k in range(3):
    a = math.radians(-90 + k * 120 + 30); dirr = U1 * math.cos(a) + U2 * math.sin(a)
    caixa(bm, CV - NN * 0.02 + dirr * 0.15, (0.05, 0.20, 0.015), 0, dirr.to_track_quat('Y', 'Z').to_matrix())
objeto("Onibus_Volante", bm, [M_BORR, M_PLAST])
bm = bmesh.new(); base_col = Vector((X, 4.74, PLAT + 0.50))
cil(bm, (CV - NN * 0.05 + base_col) / 2, 0.035, (CV - NN * 0.05 - base_col).length, (CV - NN * 0.05 - base_col), 0, 12)
objeto("Onibus_Cab_Coluna", bm, [M_PLAST])
# ---- pedais de assoalho (gira em X na base): acelerador à direita, freio, embreagem à esquerda
def pedal(nome, x, larg, alto):
    piv = Vector((x, 4.80, PLAT + 0.02)); bm = bmesh.new(); incl = Matrix.Rotation(math.radians(-40), 3, 'X')   # inclinado para o motorista
    caixa(bm, piv + incl @ Vector((0, 0, alto / 2 + 0.02)), (larg, 0.025, alto), 0, incl, pivo=piv)
    caixa(bm, piv + incl @ Vector((0, 0.015, 0.03)), (0.03, 0.03, 0.06), 1, incl, pivo=piv)   # dobradiça
    ob = objeto(nome, bm, [M_BORR, M_MET], piv); ob.rotation_mode = 'XYZ'; ob["sinal"] = -1.0; return ob
pedal("Onibus_Pedal_Acel", X + 0.17, 0.08, 0.24)       # direita do motorista = +X local
pedal("Onibus_Pedal_Freio", X - 0.02, 0.12, 0.17)
pedal("Onibus_Pedal_Embr", X - 0.15, 0.12, 0.17)
# ---- alavanca de câmbio: à direita do banco, saindo de um console no piso da plataforma
bm = bmesh.new(); caixa(bm, (X + 0.36, 4.18, PLAT + 0.12), (0.16, 0.24, 0.24), 0)
objeto("Onibus_Cab_Console", bm, [M_PLAST])
piv = Vector((X + 0.36, 4.18, PLAT + 0.24)); bm = bmesh.new(); incl = Matrix.Rotation(math.radians(18), 3, 'X')   # inclinada para o motorista
topo = piv + incl @ Vector((0, 0, 0.42))
cil(bm, (piv + topo) / 2, 0.012, 0.42, topo - piv, 1, 10, pivo=piv)
vs = bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=0.028)["verts"]; bmesh.ops.translate(bm, vec=topo - piv, verts=vs)
for f in {f for v in vs for f in v.link_faces}: f.material_index = 0
cil(bm, Vector((0, 0, 0.03)) + piv, 0.045, 0.06, (0, 0, 1), 0, 14, pivo=piv, r2=0.02)    # coifa
ob = objeto("Onibus_Alavanca", bm, [M_PLAST, M_MET], piv); ob.rotation_mode = 'XYZ'
print("cabine do ônibus montada:", [o.name for o in col.objects if o.name.startswith(("Onibus_Cab", "Onibus_Volante", "Onibus_Pedal", "Onibus_Alavanca"))])
