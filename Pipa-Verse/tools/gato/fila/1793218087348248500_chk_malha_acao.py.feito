# Malha do gato numa ação, quadro a quadro: arestas esmagadas (<0,6)/esticadas (>1,5) no corpo todo e faces que VIRARAM
# (normal girou > 100° em relação ao repouso, no referencial do osso dominante = pele dobrada por dentro / lasca).
import bpy, math
arm = bpy.data.objects["Gato_rig"]; g = bpy.data.objects["Gato"]; sc = bpy.context.scene
ACAO = globals().get("ACAO", "correr"); ac = bpy.data.actions[ACAO]; arm.animation_data.action = ac; T = int(ac.frame_end) + 1
V0 = [v.co.copy() for v in g.data.vertices]
E0 = [(e.vertices[0], e.vertices[1], (V0[e.vertices[0]] - V0[e.vertices[1]]).length) for e in g.data.edges]
grp = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
dom = [grp(v) for v in g.data.vertices]
pior = []
for f in range(T):
    sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    esm = est = 0
    for a, b, l0 in E0:
        if l0 < 1e-6: continue
        r = (me.vertices[a].co - me.vertices[b].co).length / l0
        esm += r < 0.6; est += r > 1.5
    vir = {}
    for p in g.data.polygons:
        n0 = p.normal; n1 = me.polygons[p.index].normal
        b = dom[p.vertices[0]]
        R = (arm.pose.bones[b].matrix @ arm.data.bones[b].matrix_local.inverted()).to_3x3() if b in arm.pose.bones else None
        n0r = (R @ n0).normalized() if R else n0
        if n0r.dot(n1) < math.cos(math.radians(100)): vir[b] = vir.get(b, 0) + 1
    g.evaluated_get(dg).to_mesh_clear()
    pior.append((f, esm, est, sum(vir.values()), dict(sorted(vir.items(), key=lambda x: -x[1])[:4])))
for p in pior: print("q%02d esmagadas %d esticadas %d faces viradas %d %s" % p)
print("RESUMO %s: máx esmagadas %d, esticadas %d, viradas %d" % (ACAO, max(p[1] for p in pior), max(p[2] for p in pior), max(p[3] for p in pior)))
