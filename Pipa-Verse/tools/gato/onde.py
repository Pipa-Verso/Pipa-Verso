import bpy
g = bpy.data.objects["Gato"]; sc = bpy.context.scene
grp = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
dom = [grp(v) for v in g.data.vertices]; V0 = [v.co.copy() for v in g.data.vertices]
for f, osso in ((10, "lombar"), (3, "mao.E"), (3, "mao.D"), (4, "coxa.E")):
    sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    pts = []
    for e in g.data.edges:
        a, b = e.vertices
        if dom[a] != osso or dom[b] != osso: continue
        l0 = (V0[a] - V0[b]).length
        if l0 < 1e-6: continue
        r = (me.vertices[a].co - me.vertices[b].co).length / l0
        if r > 1.5 or r < 0.6:
            w = {g.vertex_groups[x.group].name: round(x.weight, 2) for x in g.data.vertices[a].groups if x.weight > 0.05}
            pts.append((tuple(round(c, 3) for c in (g.matrix_world @ V0[a])), round(r, 2), w))
    g.evaluated_get(dg).to_mesh_clear()
    print("q", f, osso, len(pts)); [print("   ", p) for p in pts[:6]]
