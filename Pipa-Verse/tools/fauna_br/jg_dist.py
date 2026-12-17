import bpy, collections
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
g = [o for o in col.all_objects if o.type == 'MESH' and len(o.data.vertices) == 12656][0]
dom = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
arm.animation_data.action = bpy.data.actions["jg_parado_a_APROVADA"]; sc.frame_set(0); bpy.context.view_layer.update()
me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); BASE = [v.co.copy() for v in me.vertices]; g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
E = [(e.vertices[0], e.vertices[1], (BASE[e.vertices[0]] - BASE[e.vertices[1]]).length) for e in g.data.edges]
for nome in globals().get("ACOES", ("jg_andar",)):
    ac = bpy.data.actions[nome]; arm.animation_data.action = ac; T = int(ac.frame_end); pior = (0, 0, 0, None)
    for f in range(0, T + 1, 2):
        sc.frame_set(f); bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); c = collections.Counter(); n = 0; mx = 0
        for a, b, l0 in E:
            if l0 < 1e-7: continue
            r = (me.vertices[a].co - me.vertices[b].co).length / l0; mx = max(mx, r)
            if r > 1.5 or r < 0.6: n += 1; c[dom(g.data.vertices[a])] += 1
        g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
        if n > pior[0]: pior = (n, f, round(mx, 2), dict(c.most_common(5)))
    print(nome, "pior quadro (vs parado neutro):", pior)
