import bpy
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
g = [o for o in col.all_objects if o.type == 'MESH' and len(o.data.vertices) == 12656][0]
dom = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
ids = [v.index for v in g.data.vertices if "Toe" in dom(v) and "_L_" in dom(v) + "_"]
print("TL vértices", len(ids), "3511 incluso?", 3511 in ids, dom(g.data.vertices[3511]))
arm.animation_data.action = bpy.data.actions["jg_andar"]
for f in (0, 5, 10):
    sc.frame_set(f); bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    zs = [(g.matrix_world @ me.vertices[i].co).z for i in ids]; print(f, "min TL %.3f" % min(zs), "v3511 %.3f" % (g.matrix_world @ me.vertices[3511].co).z, "ação", arm.animation_data.action.name, "nla", len(arm.animation_data.nla_tracks))
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
