# pele da mão x manopla: menor distância (negativo = dentro) e quantos vértices encostam (<3 mm)
import bpy
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions["pedalar_bmx"]; sc.frame_set(0)
C = bpy.data.objects["Default"]; dg = bpy.context.evaluated_depsgraph_get()
gr = {g.index: g.name for g in C.vertex_groups}
mc = C.evaluated_get(dg).to_mesh(); M = C.matrix_world
for l, n in (("Left", "Grip"), ("Right", "Grip.001")):
    o = bpy.data.objects[n]; mo = o.evaluated_get(dg).to_mesh()
    bvh = BVHTree.FromPolygons([o.matrix_world @ v.co for v in mo.vertices], [tuple(p.vertices) for p in mo.polygons]); o.evaluated_get(dg).to_mesh_clear()
    ds = []
    for v in mc.vertices:
        if v.groups and gr[max(v.groups, key=lambda x: x.weight).group].startswith(l + "Hand"):
            p = M @ v.co; h = bvh.find_nearest(p, 0.05)
            if h[0] is not None: ds.append(((p - h[0]).dot(h[1]), gr[max(v.groups, key=lambda x: x.weight).group]))
    ds.sort()
    print(l, "mais perto", round(ds[0][0] * 1000, 1), "mm", ds[0][1], "| encostando (<3 mm):", sum(1 for d, _ in ds if 0 <= d < 0.003), "| dentro:", sum(1 for d, _ in ds if d < 0))
C.evaluated_get(dg).to_mesh_clear()
