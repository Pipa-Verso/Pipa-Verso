import bpy, collections
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
g = [o for o in col.all_objects if o.type == 'MESH' and len(o.data.vertices) == 12656][0]
if bpy.context.screen and bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
ad = arm.animation_data
for tr in list(ad.nla_tracks): ad.nla_tracks.remove(tr)
dom = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
for nome in ("jg_parado_a", "jg_espreguicar", "jg_parado_b"):
    ad.action = bpy.data.actions[nome]; T = int(ad.action.frame_end); c = collections.Counter(); mn = {}
    for f in range(0, T + 1, 2):
        sc.frame_set(f); bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        for v in me.vertices:
            z = (g.matrix_world @ v.co).z
            if z < -0.002:
                n = dom(g.data.vertices[v.index]); c[n] += 1; mn[n] = min(mn.get(n, 0), z)
        g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
    print(nome, {k: (n, round(mn[k] * 1000, 1)) for k, n in c.most_common(6)})
