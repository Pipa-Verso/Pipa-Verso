import bpy, math
from mathutils import Vector as V, Euler
sc = bpy.context.scene; g0 = bpy.data.objects["mesh_0"]; sc.frame_set(0); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
me = g0.evaluated_get(dg).to_mesh(); M = g0.matrix_world; ruins = []
for e in g0.data.edges:
    a, b = e.vertices; l0 = (g0.data.vertices[a].co - g0.data.vertices[b].co).length
    if l0 < 1e-7: continue
    r = (me.vertices[a].co - me.vertices[b].co).length / l0
    if r > 1.5 or r < 0.6: p = M @ me.vertices[a].co; ruins.append((round(r, 2), tuple(round(x * 3.2, 3) for x in p), g0.vertex_groups[max(g0.data.vertices[a].groups, key=lambda x: x.weight).group].name))
g0.evaluated_get(dg).to_mesh_clear()
for r in sorted(ruins, reverse=True): print(r)
