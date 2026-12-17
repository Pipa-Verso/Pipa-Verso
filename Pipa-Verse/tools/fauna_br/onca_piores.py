import bpy, collections
g = bpy.data.objects["Onca"]; arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene; arm.animation_data.action = bpy.data.actions["on_andar"]
grp = lambda v: sorted(((g.vertex_groups[x.group].name, round(x.weight, 2)) for x in v.groups), key=lambda t: -t[1])[:3]
for q in (40, 70, 110):
    sc.frame_set(q); bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); r = []
    for e in g.data.edges:
        a, b = e.vertices; l0 = (g.data.vertices[a].co - g.data.vertices[b].co).length
        if l0 < 1e-6: continue
        x = (me.vertices[a].co - me.vertices[b].co).length / l0
        if x > 1.4: r.append((round(x, 2), a, b))
    r.sort(reverse=True); print(f"q{q}: {len(r)} arestas >1,4")
    for x, a, b in r[:10]:
        va, vb = g.data.vertices[a], g.data.vertices[b]; print("  ", x, tuple(round(c, 3) for c in va.co), grp(va), "|", tuple(round(c, 3) for c in vb.co), grp(vb), "comp", round((va.co - vb.co).length * 1000, 1), "mm")
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
