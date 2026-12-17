import bpy, collections
g = bpy.data.objects["Quati"]; arm = bpy.data.objects["Quati_rig"]; arm.animation_data.action = bpy.data.actions["qt_andar"]; bpy.context.scene.frame_set(2); bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); c = collections.Counter(); zs = []
grp = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name
for e in g.data.edges:
    a, b = e.vertices; l0 = (g.data.vertices[a].co - g.data.vertices[b].co).length
    if l0 < 1e-6: continue
    r = (me.vertices[a].co - me.vertices[b].co).length / l0
    if r > 1.5 or r < 0.6: c[grp(g.data.vertices[a])] += 1; zs.append(round(g.data.vertices[a].co.z, 3))
g.evaluated_get(dg).to_mesh_clear()
print("q2 arestas ruins por osso:", dict(c.most_common(10)))
zs.sort(); print("altura (repouso) dessas arestas: mín", zs[0], "mediana", zs[len(zs) // 2], "máx", zs[-1])
