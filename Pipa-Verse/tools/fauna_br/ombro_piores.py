import bpy, collections
g = bpy.data.objects["Onca"]; arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene; arm.animation_data.action = bpy.data.actions["on_andar"]
grp = lambda v: sorted(((g.vertex_groups[x.group].name, round(x.weight, 2)) for x in v.groups), key=lambda t: -t[1])[:3]
for q in (0, 7, 23):
    sc.frame_set(q); bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); r = []
    for e in g.data.edges:
        a, b = e.vertices; va = g.data.vertices[a]
        if not (va.co.y < -0.22 and va.co.z > 0.38 and abs(va.co.x - 0.0095) > 0.04): continue
        l0 = (va.co - g.data.vertices[b].co).length
        if l0 < 1e-6: continue
        x = (me.vertices[a].co - me.vertices[b].co).length / l0
        if x > 1.3 or x < 0.7: r.append((round(x, 2), a))
    print(f"q{q}: {len(r)} arestas fora de 0,7–1,3 no ombro/frente")
    c = collections.Counter(tuple(n for n, _ in grp(g.data.vertices[a])[:2]) for _, a in r); print("   pares de osso:", c.most_common(5))
    zs = [g.data.vertices[a].co for _, a in r]
    if zs: print("   região y", round(min(p.y for p in zs), 3), round(max(p.y for p in zs), 3), "z", round(min(p.z for p in zs), 3), round(max(p.z for p in zs), 3), "|x-C|", round(min(abs(p.x - 0.0095) for p in zs), 3), round(max(abs(p.x - 0.0095) for p in zs), 3))
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
