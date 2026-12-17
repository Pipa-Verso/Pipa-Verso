import bpy, collections
g = bpy.data.objects["Onca"]; arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene
dom = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
for nome, q in (("on_deitar", 34), ("on_deitado", 42)):
    arm.animation_data.action = bpy.data.actions[nome]; sc.frame_set(q); bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    low = collections.Counter(dom(g.data.vertices[v.index]) for v in me.vertices if v.co.z < -0.003)
    c = collections.Counter()
    for e in g.data.edges:
        a, b = e.vertices; l0 = (g.data.vertices[a].co - g.data.vertices[b].co).length
        if l0 < 1e-6: continue
        r = (me.vertices[a].co - me.vertices[b].co).length / l0
        if r > 1.5 or r < 0.6: c[dom(g.data.vertices[a])] += 1
    print(nome, q, "abaixo do chão:", dict(low.most_common(6)), "| ruins:", dict(c.most_common(8)))
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
