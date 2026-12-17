import bpy
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
g = [o for o in col.all_objects if o.type == 'MESH' and len(o.data.vertices) == 12656][0]
dom = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
ids = [v.index for v in g.data.vertices if ("Finger" in dom(v) or "Wrist" in dom(v)) and "_L_" in dom(v) + "_"]
arm.animation_data.action = bpy.data.actions["jg_parado_b"]; prev = None; out = []
for f in range(0, 117):
    sc.frame_set(f); bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    pos = [g.matrix_world @ me.vertices[i].co for i in ids]; g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
    if prev:
        apo = [i for i in range(len(pos)) if pos[i].z < 0.012 and prev[i].z < 0.012]
        if apo:
            d = max((pos[i] - prev[i]).length for i in apo)
            if d > 0.004: out.append((f, round(d * 1000, 1), len(apo)))
    prev = pos
print(out)
