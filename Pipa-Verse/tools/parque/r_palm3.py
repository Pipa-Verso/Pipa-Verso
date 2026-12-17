import bpy, bmesh
from mathutils import Vector, Matrix
bpy.context.view_layer.update()
partes = [bpy.data.objects["Palm Leaves_Palm Tree by 00amza_0"], bpy.data.objects["Palm Stem_Palm Tree by 00amza_0"]]
bm = bmesh.new()
mats = []
for o in partes:
    me = o.data.copy(); me.transform(o.matrix_world)
    for mt in me.materials:
        if mt not in mats: mats.append(mt)
    bm.from_mesh(me); bpy.data.meshes.remove(me)
novo = bpy.data.meshes.new("LIB_Palmeira_glb"); bm.to_mesh(novo); bm.free()
for mt in mats: novo.materials.append(mt)
vs = [v.co for v in novo.vertices]
mn = Vector([min(v[i] for v in vs) for i in range(3)]); mx = Vector([max(v[i] for v in vs) for i in range(3)])
# centro na base da haste (centro XY da caixa do tronco)
st = partes[1]; bb = [st.matrix_world @ Vector(c) for c in st.bound_box]
cx = sum(v.x for v in bb) / 8; cy = sum(v.y for v in bb) / 8
novo.transform(Matrix.Translation((-cx, -cy, -mn.z)))
H = mx.z - mn.z
print("palmeira glb dim", tuple(round(mx[i] - mn[i], 2) for i in range(3)), "faces", len(novo.polygons))
lib = bpy.data.objects["LIB_Palmeira"]; velho = lib.data
n = 0
for o in bpy.data.objects:
    if o.type == 'MESH' and o.data == velho:
        s = o.scale.x * 8.68 / H   # mantém a altura escolhida
        o.data = novo; o.scale = (s, s, s); n += 1
novo.name = "LIB_Palmeira"
print("trocadas", n, "altura base", round(H, 2))
# remove importação
for o in list(bpy.data.objects):
    if o.name in ("9bb7e90d35ae4d329247e6d8b42ec710.fbx", "Palm Leaves", "Palm Stem", "RootNode", "Sketchfab_model") or o in partes:
        bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.outliner.orphans_purge(do_recursive=True)
import sys
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\parque")
import gerar_parque as G
G.LIB_H["LIB_Palmeira"] = H
print(G.foto("perto_palmeira", (-60, -40, 25), (-75, -10, 3), lente=35))
