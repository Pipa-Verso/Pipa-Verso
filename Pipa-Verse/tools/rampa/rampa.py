# Rampa no fim da Rua Vila–Laje (Unity x −66,9..−53,0, z 171,5→175,0): o bairro Laje Nova ficou 0,25 m acima da rua
# na montagem da cidade e o degrau automático do jogador só sobe 0,20 m. Asfalto sobe 0,00→0,25; as calçadas 0,14→0,25
# (o meio-fio some até a Laje Nova). Coordenadas do Blender = Unity (x, z, y). 3,5 m → 7 %.
import bpy, bmesh
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
Z0, Z1, TOPO = 171.5, 175.0, 0.25
FAIXAS = [("Calcada_oeste", -66.9, -64.9, 0.140, "calcada"), ("Asfalto", -64.9, -55.4, 0.002, "asfalto"), ("Calcada_leste", -55.4, -53.0, 0.140, "calcada")]
def mat(n, c):
    m = bpy.data.materials.get(n) or bpy.data.materials.new(n); m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = c; m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.9
    return m
MAT = {"asfalto": mat("asfalto", (0.10, 0.10, 0.11, 1)), "calcada": mat("calcada", (0.55, 0.53, 0.50, 1))}
col = bpy.data.collections.get("Rampa_LajeNova") or bpy.data.collections.new("Rampa_LajeNova")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
raiz = bpy.data.objects.new("Rampa_entrada_LajeNova", None); col.objects.link(raiz)
for nome, xa, xb, y0, m in FAIXAS:
    bm = bmesh.new()
    # sólido: topo inclinado de (Z0, y0) a (Z1, TOPO), fundo em 0 (assenta na rua)
    v = [bm.verts.new(p) for p in [(xa, Z0, y0), (xb, Z0, y0), (xb, Z1, TOPO), (xa, Z1, TOPO), (xa, Z0, 0.0), (xb, Z0, 0.0), (xb, Z1, 0.0), (xa, Z1, 0.0)]]
    for f in [(0, 1, 2, 3), (7, 6, 5, 4), (4, 5, 1, 0), (5, 6, 2, 1), (6, 7, 3, 2), (7, 4, 0, 3)]: bm.faces.new([v[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); o.data.materials.append(MAT[m]); col.objects.link(o); o.parent = raiz
# referência: pedaço da rua antes (0,0 / 0,14) e do chão da Laje Nova depois (0,25), transparentes, só para ver a junção
for nome, za, zb, y in (("ref_rua", 160.0, Z0, 0.002), ("ref_laje", Z1, Z1 + 8.0, TOPO)):
    me = bpy.data.meshes.new(nome); me.from_pydata([(-70, za, y), (-50, za, y), (-50, zb, y), (-70, zb, y)], [], [(0, 1, 2, 3)])
    o = bpy.data.objects.new(nome, me); m2 = mat("ref_" + nome, (0.3, 0.6, 0.3, 1) if "laje" in nome else (0.2, 0.2, 0.25, 1)); o.data.materials.append(m2); col.objects.link(o)
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces[0]; sp.shading.type = 'MATERIAL'; r = sp.region_3d
            from mathutils import Vector, Euler; import math
            r.view_location = Vector((-60, 173.5, 0.1)); r.view_rotation = Euler((math.radians(72), 0, math.radians(-125))).to_quaternion(); r.view_distance = 16
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Laje nova\Rampa_entrada_Laje_Nova.blend")
print("rampa feita:", [o.name for o in col.objects])
