import bpy, collections
g = bpy.data.objects["Gamba"]; arm = bpy.data.objects["Gamba_rig"]; sc = bpy.context.scene; arm.animation_data.action = bpy.data.actions["gb_andar"]
grp = lambda v: sorted(((g.vertex_groups[x.group].name, round(x.weight, 2)) for x in v.groups), key=lambda t: -t[1])[:3]
for q in (3, 7, 11):
    sc.frame_set(q); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    pior = []
    for e in g.data.edges:
        a, b = e.vertices; pa, pb = g.data.vertices[a].co, g.data.vertices[b].co; l0 = (pa - pb).length
        if l0 < 1e-6 or not (abs(pa.x) < 0.06 and -0.02 < pa.y < 0.16 and pa.z < 0.10): continue
        r = (me.vertices[a].co - me.vertices[b].co).length / l0
        if r > 1.5 or r < 0.6: pior.append((round(r, 2), a))
    pior.sort(reverse=True); vs = sorted(set(a for _, a in pior))
    print(f"q{q}: {len(pior)} arestas ruins na traseira; piores {pior[:4]}")
    c = collections.Counter(grp(g.data.vertices[a])[0][0] for a in vs); print("   osso dominante:", dict(c.most_common(6)))
    for a in vs[:6]:
        v = g.data.vertices[a]; print("   v", a, "repouso", tuple(round(x, 3) for x in v.co), "pose", tuple(round(x, 3) for x in me.vertices[a].co), grp(v))
    g.evaluated_get(dg).to_mesh_clear()
