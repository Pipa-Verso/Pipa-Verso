import bpy
m = bpy.data.materials["Concreto_claro"]; print(dict(m.items()))
o = bpy.data.objects["Marquise.002"]; me = o.data; uv = me.uv_layers.active
p = [p for p in me.polygons if me.materials[p.material_index].name == "Concreto_claro"][0]
for li in p.loop_indices[:4]:
    v = o.matrix_world @ me.vertices[me.loops[li].vertex_index].co; print(tuple(round(c, 2) for c in v), tuple(round(c, 3) for c in uv.data[li].uv))
