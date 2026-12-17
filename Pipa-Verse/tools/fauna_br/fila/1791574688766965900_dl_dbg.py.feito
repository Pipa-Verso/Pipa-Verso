import bpy, collections, math
g = bpy.data.objects["Onca"]; arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene
dom = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
arm.animation_data.action = bpy.data.actions["on_de_lado"]
for q in (0, 12, 30):
    sc.frame_set(q); bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    c = collections.Counter(dom(g.data.vertices[v.index]) for v in me.vertices if v.co.z < -0.001); print("de_lado", q, dict(c.most_common(5)), round(min(v.co.z for v in me.vertices) * 1000, 1))
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
arm.animation_data.action = bpy.data.actions["on_rolar"]
for q in (28, 30, 31, 32, 34):
    sc.frame_set(q); bpy.context.view_layer.update(); P = arm.pose.bones["braco.D"]
    print("rolar", q, "braço.D dir", tuple(round(x, 2) for x in (P.tail - P.head).normalized()), "cotovelo", tuple(round(x, 3) for x in arm.pose.bones["antebraco.D"].head))
