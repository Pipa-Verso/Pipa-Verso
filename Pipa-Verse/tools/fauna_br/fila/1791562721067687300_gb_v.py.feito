import bpy, bmesh
g = bpy.data.objects["Gamba"]; arm = bpy.data.objects["Gamba_rig"]; sc = bpy.context.scene; arm.animation_data.action = bpy.data.actions["gb_andar"]
grp = lambda v: sorted(((g.vertex_groups[x.group].name, round(x.weight, 2)) for x in v.groups), key=lambda t: -t[1])[:4]
bm = bmesh.new(); bm.from_mesh(g.data); bm.verts.ensure_lookup_table()
for q in (1, 9):
    sc.frame_set(q); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    print("== q", q)
    for i in range(1355, 1370):
        v = g.data.vertices[i]; d = me.vertices[i].co - v.co
        print(i, "rep", tuple(round(x, 3) for x in v.co), "desloc", tuple(round(x, 3) for x in d), grp(v), "viz", len(bm.verts[i].link_edges))
    # maiores deslocamentos verticais para baixo na barriga, relativos à média dos vizinhos
    pior = []
    for v in bm.verts:
        p = g.data.vertices[v.index].co
        if abs(p.x) > 0.07 or not (-0.12 < p.y < 0.14) or p.z > 0.11: continue
        nv = [e.other_vert(v).index for e in v.link_edges]
        rel = (me.vertices[v.index].co - sum((me.vertices[j].co for j in nv), type(p)()) / len(nv)) - (p - sum((g.data.vertices[j].co for j in nv), type(p)()) / len(nv))
        pior.append((round(rel.length * 1000, 1), v.index, tuple(round(x, 3) for x in p), grp(g.data.vertices[v.index])[:2]))
    pior.sort(reverse=True); print("mais saltados da superfície (mm):", pior[:8])
    g.evaluated_get(dg).to_mesh_clear()
bm.free()
