# quanto a pele entra no selim: para os vértices do quadril acima do selim, distância vertical até o topo dele (raio p/ baixo)
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions["pedalar_sentado_bmx"]
C = bpy.data.objects["Default"]; S = [o for o in bpy.data.objects["BMX_Azul"].children if o.name.startswith("Seat")][0]
for fr in (0, 9, 18, 27, 33):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    bvh = BVHTree.FromPolygons([S.matrix_world @ v.co for v in S.data.vertices], [tuple(p.vertices) for p in S.data.polygons])
    mc = C.evaluated_get(dg).to_mesh(); pts = [C.matrix_world @ v.co for v in mc.vertices]; C.evaluated_get(dg).to_mesh_clear()
    pior = 0
    for p in pts:
        h = bvh.ray_cast(p + Vector((0, 0, 0.3)), Vector((0, 0, -1)))
        if h[0] is not None and h[0].z - p.z > 0 and h[0].z - p.z < 0.05: pior = max(pior, h[0].z - p.z)
    print(fr, "pele mais funda abaixo do topo do selim:", round(pior * 1000, 1), "mm")
