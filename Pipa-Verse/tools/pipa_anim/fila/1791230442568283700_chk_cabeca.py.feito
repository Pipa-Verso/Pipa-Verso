# cabeça/rosto/pescoço x seda: folga mínima (positivo = abaixo da seda) em vários quadros
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene; C = bpy.data.objects["Default"]; R = bpy.data.objects.get("unified-face"); K = bpy.data.objects["pipa_planar"]
me = K.data
seda = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
nomes = {g.index: g.name for g in C.vertex_groups}
ids = [v.index for v in C.data.vertices if v.groups and any(k in nomes[max(v.groups, key=lambda x: x.weight).group] for k in ("Head", "Neck", "Face", "Ear", "Brow", "Eye", "Nose", "Jaw", "Cheek"))]
for fr in (0, 8, 15, 23, 30, 45):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    pts = []
    mc = C.evaluated_get(dg).to_mesh(); inv = K.matrix_world.inverted() @ C.matrix_world
    pts += [inv @ mc.vertices[i].co for i in ids]; C.evaluated_get(dg).to_mesh_clear()
    if R:
        mr = R.evaluated_get(dg).to_mesh(); inv2 = K.matrix_world.inverted() @ R.matrix_world
        pts += [inv2 @ v.co for v in mr.vertices]; R.evaluated_get(dg).to_mesh_clear()
    folga = 9.0
    for p in pts:
        hit = seda.ray_cast(Vector((p.x, p.y, 1.0)), Vector((0, 0, -1)))
        if hit[0] is not None: folga = min(folga, hit[0].z - p.z)
    print(fr, f"folga cabeça-pipa {folga*1000:.1f} mm")
