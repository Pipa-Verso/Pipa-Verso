import bpy
arm = bpy.data.objects["Gato_rig"]; g = bpy.data.objects["Gato"]; sc = bpy.context.scene
grp = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
dom = [grp(v) for v in g.data.vertices]; V0 = [v.co.copy() for v in g.data.vertices]
for f in (4, 9):
    sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    est = {}; esm = {}
    for e in g.data.edges:
        a, b = e.vertices; l0 = (V0[a] - V0[b]).length
        if l0 < 1e-6: continue
        r = (me.vertices[a].co - me.vertices[b].co).length / l0
        k = dom[a] if dom[a] == dom[b] else dom[a] + "/" + dom[b]
        if r > 1.5: est[k] = est.get(k, 0) + 1
        if r < 0.6: esm[k] = esm.get(k, 0) + 1
    g.evaluated_get(dg).to_mesh_clear()
    print("q", f, "esticadas", sorted(est.items(), key=lambda x: -x[1])[:8]); print("   esmagadas", sorted(esm.items(), key=lambda x: -x[1])[:8])
