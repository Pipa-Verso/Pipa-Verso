import bpy
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
g = [o for o in col.all_objects if o.type == 'MESH' and len(o.data.vertices) == 12656][0]
dom = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
GR = {"FL": ("Finger", "_L_"), "FR": ("Finger", "_R_"), "TL": ("Toe", "_L_"), "TR": ("Toe", "_R_")}
IDS = {k: [v.index for v in g.data.vertices if a in dom(v) and b in dom(v) + "_"] for k, (a, b) in GR.items()}
arm.animation_data.action = bpy.data.actions[globals().get("AC", "jg_andar")]
lin = {k: [] for k in IDS}
for f in range(0, 31):
    sc.frame_set(f); bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    for k, ids in IDS.items(): lin[k].append(round(min((g.matrix_world @ me.vertices[i].co).z for i in ids) * 1000))
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
for k, v in lin.items(): print(k, "altura mínima da pata por quadro (mm):", v)
