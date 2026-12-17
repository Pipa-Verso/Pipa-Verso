# Semáforo de coluna (06/10/2026, Eduardo: "coloca semáforo nos cruzamentos"). Padrão brasileiro de rua urbana:
# coluna de aço galvanizado Ø 114 mm, 3,2 m; grupo focal veicular de 3 focos de 200 mm (vermelho em cima, amarelo, verde),
# caixa preta de policarbonato 0,30 x 0,26 x 0,90 m com pala (viseira) em cada foco e anteparo preto de contraste.
# Base da coluna no chão (origem). O grupo focal olha para -Y (de frente para os carros que chegam).
# Focos = objetos separados "Semaforo_Foco_Vermelho/Amarelo/Verde" (o Unity acende/apaga cada um).
import bpy, bmesh, math
from mathutils import Vector, Matrix
NOME = "Semaforo"
if NOME in bpy.data.collections:
    c = bpy.data.collections[NOME]; bpy.data.batch_remove(ids=list(c.all_objects)); bpy.data.collections.remove(c)
col = bpy.data.collections.new(NOME); bpy.context.scene.collection.children.link(col)
def mat(nome, cor, rug=0.5, met=0.0, emi=None):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug; b.inputs["Metallic"].default_value = met
    if emi: b.inputs["Emission Color"].default_value = (*emi, 1); b.inputs["Emission Strength"].default_value = 0.0
    m.diffuse_color = (*cor, 1); return m
M_ACO = mat("Sem_Aco_galvanizado", (0.55, 0.56, 0.57), 0.45, 0.85); M_PRETO = mat("Sem_Caixa_preta", (0.03, 0.03, 0.035), 0.55)
M_V = mat("Sem_Lente_vermelha", (0.35, 0.03, 0.02), 0.2, emi=(1.0, 0.08, 0.05))
M_A = mat("Sem_Lente_amarela", (0.38, 0.24, 0.02), 0.2, emi=(1.0, 0.62, 0.05))
M_G = mat("Sem_Lente_verde", (0.02, 0.28, 0.12), 0.2, emi=(0.1, 1.0, 0.45))
def obj(nome, bm, ms, loc=(0, 0, 0)):
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    for m in ms: me.materials.append(m)
    for p in me.polygons: p.use_smooth = True
    o = bpy.data.objects.new(nome, me); col.objects.link(o); o.location = loc; return o
raiz = bpy.data.objects.new(NOME, None); col.objects.link(raiz); raiz.empty_display_type = 'ARROWS'; raiz.location = (40.0, 0.0, 0.0)
H_COL, H_CX = 3.2, 2.55                           # topo da coluna; centro do grupo focal
# coluna + base (flange) + tampa
bm = bmesh.new()
bmesh.ops.create_cone(bm, cap_ends=True, segments=20, radius1=0.057, radius2=0.057, depth=H_COL, matrix=Matrix.Translation((0, 0, H_COL / 2)))
bmesh.ops.create_cone(bm, cap_ends=True, segments=20, radius1=0.15, radius2=0.12, depth=0.06, matrix=Matrix.Translation((0, 0, 0.03)))
bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=6, radius=0.062, matrix=Matrix.Translation((0, 0, H_COL)))
o = obj("Semaforo_Coluna", bm, [M_ACO]); o.parent = raiz
# caixa do grupo focal (presa na coluna por braçadeiras), anteparo, palas
bm = bmesh.new(); Y0 = -0.21                       # face da frente da caixa (para os carros)
bmesh.ops.create_cube(bm, size=1, matrix=Matrix.Translation((0, Y0 + 0.13, H_CX)) @ Matrix.Diagonal((0.30, 0.26, 0.90, 1)))
bmesh.ops.create_cube(bm, size=1, matrix=Matrix.Translation((0, Y0 + 0.265, H_CX)) @ Matrix.Diagonal((0.48, 0.012, 1.08, 1)))   # anteparo
for dz in (0.30, -0.30):
    bmesh.ops.create_cube(bm, size=1, matrix=Matrix.Translation((0, -0.03, H_CX + dz)) @ Matrix.Diagonal((0.12, 0.10, 0.05, 1)))   # braçadeira
for k in range(3):
    z = H_CX + 0.28 - k * 0.28
    # pala: meio cilindro aberto em cima do foco
    vs = []; n = 10; r1, r2 = 0.125, 0.135
    for i in range(n + 1):
        a = math.pi * i / n
        for rr in (r1, r2):
            for y in (Y0, Y0 - 0.20):
                vs.append(bm.verts.new((rr * math.cos(a), y, z + rr * math.sin(a) * 0.95)))
    for i in range(n):
        b = 4 * i; q = lambda j: vs[b + j]; q2 = lambda j: vs[b + 4 + j]
        bm.faces.new((q(0), q2(0), q2(1), q(1))); bm.faces.new((q(2), q(3), q2(3), q2(2)))
        bm.faces.new((q(1), q2(1), q2(3), q(3))); bm.faces.new((q(0), q(2), q2(2), q2(0)))
o = obj("Semaforo_Caixa", bm, [M_PRETO]); o.parent = raiz
# focos (lentes 200 mm, levemente abauladas)
for k, (nm, m) in enumerate((("Vermelho", M_V), ("Amarelo", M_A), ("Verde", M_G))):
    z = H_CX + 0.28 - k * 0.28; bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=10, radius=0.1, matrix=Matrix.Translation((0, Y0 + 0.02, 0)) @ Matrix.Diagonal((1, 0.25, 1, 1)))
    o = obj("Semaforo_Foco_" + nm, bm, [m], (0, 0, z)); o.parent = raiz
for o in col.objects:
    if o is not raiz: o.matrix_parent_inverse = Matrix.Identity(4)
print("semáforo montado:", [o.name for o in col.objects])
