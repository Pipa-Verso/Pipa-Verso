import bpy, math
arm = bpy.data.objects["Galinha_rig"]; g = bpy.data.objects["Galinha"]; sc = bpy.context.scene; arm.animation_data.action = bpy.data.actions["bicar"]
prev = None
for f in range(0, 16):
    sc.frame_set(f); bpy.context.view_layer.update(); pb = arm.pose.bones["pescoco"]; v = pb.tail - pb.head
    a = math.degrees(math.atan2(v.z, -v.y)); print(f"q{f:2d} pescoço {a:+6.1f}°" + (f"  Δ {a - prev:+.1f}" if prev is not None else "")); prev = a
idx = [v.index for v in g.data.vertices for x in v.groups if g.vertex_groups[x.group].name == "dedos.D" and x.weight > 0.5 and v.co.z < 0.008]
sc.frame_set(0); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); p0 = {i: me.vertices[i].co.copy() for i in idx}; g.evaluated_get(dg).to_mesh_clear()
sc.frame_set(12); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
pior = sorted(idx, key=lambda i: -(me.vertices[i].co - p0[i]).length)[:5]
for i in pior:
    v = g.data.vertices[i]; print("vértice", i, "repouso", tuple(round(x,3) for x in v.co), "mexe", round((me.vertices[i].co - p0[i]).length*1000, 1), "mm", {g.vertex_groups[x.group].name: round(x.weight,2) for x in v.groups})
g.evaluated_get(dg).to_mesh_clear()
