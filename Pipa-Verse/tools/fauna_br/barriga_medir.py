# Barriga por POSIÇÃO (não por osso): pontos entre as patas, sob o casco. Mostra deformação das arestas e quanto cada ponto desce no andar.
import bpy, collections
g = bpy.data.objects["Tatu"]; arm = bpy.data.objects["Tatu_rig"]; sc = bpy.context.scene; ac = bpy.data.actions[globals().get("ACAO", "tt_andar")]; arm.animation_data.action = ac
X0, Y0, Y1, Z1 = 0.055, -0.27, -0.06, 0.10
B = [v.index for v in g.data.vertices if abs(v.co.x) < X0 and Y0 < v.co.y < Y1 and v.co.z < Z1]; SB = set(B)
grp = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
print("pontos da barriga", len(B), "| osso dominante:", dict(collections.Counter(grp(g.data.vertices[i]) for i in B).most_common(8)))
E = [(a, b, (g.data.vertices[a].co - g.data.vertices[b].co).length) for a, b in (e.vertices for e in g.data.edges) if a in SB and b in SB]
pior = (0, 0, 0, 0)
for f in range(int(ac.frame_range[0]), int(ac.frame_range[1]) + 1):
    sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    rs = [(me.vertices[a].co - me.vertices[b].co).length / l0 for a, b, l0 in E if l0 > 1e-6]; ruins = sum(1 for r in rs if r > 1.3 or r < 0.75)
    desce = max(g.data.vertices[i].co.z - me.vertices[i].co.z for i in B)
    if ruins > pior[0]: pior = (ruins, f, round(max(rs), 2), round(desce * 1000, 1))
    g.evaluated_get(dg).to_mesh_clear()
print("barriga pior quadro: arestas fora de 0,75–1,3 =", pior[0], "| q", pior[1], "| máx esticada", pior[2], "| ponto que mais desce (mm)", pior[3])
