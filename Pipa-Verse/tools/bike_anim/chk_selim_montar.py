# vértices do corpo DENTRO do selim (paridade de raios em 3 direções) e menor distância ao selim
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions["montar_bike"]
C = bpy.data.objects["Default"]; S = bpy.data.objects["Saddle"]
for fr in range(0, 37, 2):
  sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
  ms = S.evaluated_get(dg).to_mesh(); bvh = BVHTree.FromPolygons([S.matrix_world @ v.co for v in ms.vertices], [tuple(p.vertices) for p in ms.polygons]); S.evaluated_get(dg).to_mesh_clear()
  mc = C.evaluated_get(dg).to_mesh(); vs = [C.matrix_world @ v.co for v in mc.vertices]; C.evaluated_get(dg).to_mesh_clear()
def dentro(p):
    n = 0
    for d in (Vector((0, 0, 1)), Vector((0, 1, 0)), Vector((1, 0, 0))):
        c, o = 0, p.copy()
        for _ in range(20):
            h = bvh.ray_cast(o, d)
            if h[0] is None: break
            c += 1; o = h[0] + d * 1e-5
        n += c % 2
    return n >= 2
  ins = [p for p in vs if dentro(p)]
  perto = min(bvh.find_nearest(p)[3] for p in vs)
  print(fr, "vértices dentro do selim:", len(ins), "| menor distância corpo-selim:", round(perto * 1000, 1), "mm")
