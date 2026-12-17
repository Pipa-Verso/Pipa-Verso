# Soma das arestas ruins (>1,5 ou <0,6) em TODO o corpo do gambá, pior quadro, + pior razão.
import bpy
g = bpy.data.objects[globals().get("OBJ_S", "Gamba")]; arm = bpy.data.objects[g.name + "_rig"]; sc = bpy.context.scene; ac = bpy.data.actions[globals().get("ACAO_S", "gb_andar")]; arm.animation_data.action = ac
E = [(e.vertices[0], e.vertices[1], (g.data.vertices[e.vertices[0]].co - g.data.vertices[e.vertices[1]].co).length) for e in g.data.edges]
pior = (0, 0, 0)
for f in range(int(ac.frame_range[0]), int(ac.frame_range[1]) + 1):
    sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    rs = [(me.vertices[a].co - me.vertices[b].co).length / l0 for a, b, l0 in E if l0 > 1e-6]; n = sum(1 for r in rs if r > 1.5 or r < 0.6)
    if n > pior[0]: pior = (n, f, round(max(rs), 2))
    g.evaluated_get(dg).to_mesh_clear()
print("TOTAL ruins pior quadro:", pior)
