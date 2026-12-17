import bpy
g = bpy.data.objects["Onca"]; arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene; ac = bpy.data.actions["on_andar"]; arm.animation_data.action = ac
R = [v.index for v in g.data.vertices if v.co.y < -0.22 and 0.20 < v.co.z < 0.60 and abs(v.co.x - 0.0095) > 0.05]; S_ = set(R)
E = [(a, b, (g.data.vertices[a].co - g.data.vertices[b].co).length) for a, b in (e.vertices for e in g.data.edges) if a in S_ and b in S_]
pior = (0, 0, 0)
for f in range(int(ac.frame_range[0]), int(ac.frame_range[1]) + 1):
    sc.frame_set(f); bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    rs = [(me.vertices[a].co - me.vertices[b].co).length / l0 for a, b, l0 in E if l0 > 1e-6]; n = sum(1 for r in rs if r > 1.3)
    if n > pior[0]: pior = (n, f, round(max(rs), 2))
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
print("OMBRO: arestas >1,3 no pior quadro", pior)
