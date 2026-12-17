# Máximo, em todos os quadros da ação, de arestas esticadas (>1,5) + esmagadas (<0,6) por osso dominante (as duas pontas no mesmo osso).
import bpy
arm = bpy.data.objects["Gato_rig"]; g = bpy.data.objects["Gato"]; sc = bpy.context.scene
ACAO = globals().get("ACAO", "correr"); ac = bpy.data.actions[ACAO]; arm.animation_data.action = ac; T = int(ac.frame_end) + 1
grp = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
dom = [grp(v) for v in g.data.vertices]; V0 = [v.co.copy() for v in g.data.vertices]
E0 = [(e.vertices[0], e.vertices[1], (V0[e.vertices[0]] - V0[e.vertices[1]]).length) for e in g.data.edges if dom[e.vertices[0]] == dom[e.vertices[1]]]
mx = {}
for f in range(T):
    sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    c = {}
    for a, b, l0 in E0:
        if l0 < 1e-6: continue
        r = (me.vertices[a].co - me.vertices[b].co).length / l0
        if r > 1.5 or r < 0.6: k = dom[a].replace(".E", "").replace(".D", ""); c[k] = c.get(k, 0) + 1
    g.evaluated_get(dg).to_mesh_clear()
    for k, v in c.items():
        if v > mx.get(k, (0, 0))[0]: mx[k] = (v, f)
print(ACAO, {k: v for k, v in sorted(mx.items(), key=lambda x: -x[1][0]) if not k.startswith("orelha")})
