# Distorção da malha em TODOS os quadros: razão do comprimento de cada aresta (quadro / repouso), por região (osso dominante).
import bpy, numpy as np, json
ACOES = globals().get("ACOES", ["andar", "correr", "idle_peso", "acenar"])
N = bpy.data.objects["Digo_novo_genies"]; C = bpy.data.objects["Digo_novo_corpo"]; N.animation_data_create()
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (N.name, C.name))
me = C.data; nv = len(me.vertices)
ed = np.empty(len(me.edges) * 2, dtype=np.int64); me.edges.foreach_get("vertices", ed); ed = ed.reshape(-1, 2)
nomes = [g.name for g in C.vertex_groups]
dom = np.full(nv, -1); melhor = np.zeros(nv)
for v in me.vertices:
    for g in v.groups:
        if g.weight > melhor[v.index]: melhor[v.index] = g.weight; dom[v.index] = g.group
reg_aresta = dom[ed[:, 0]]
N.animation_data_create(); N.animation_data.action = None
for pb in N.pose.bones: pb.matrix_basis.identity()
dg = bpy.context.evaluated_depsgraph_get(); bpy.context.view_layer.update()
def coords():
    ev = C.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = ev.to_mesh()
    a = np.empty(len(m.vertices) * 3); m.vertices.foreach_get("co", a); ev.to_mesh_clear(); return a.reshape(-1, 3)
c0 = coords(); L0 = np.linalg.norm(c0[ed[:, 0]] - c0[ed[:, 1]], axis=1); ok = L0 > 1e-5
res = {}
for nome in ACOES:
    a = bpy.data.actions[nome]; N.animation_data.action = a
    if N.animation_data.action_slot is None and len(a.slots): N.animation_data.action_slot = a.slots[0]
    f0, f1 = int(a.frame_range[0]), int(a.frame_range[1]); passo = max(1, (f1 - f0) // 60)
    pior = {}
    for f in range(f0, f1 + 1, passo):
        bpy.context.scene.frame_set(f); c = coords()
        r = np.linalg.norm(c[ed[:, 0]] - c[ed[:, 1]], axis=1)[ok] / L0[ok]
        d = np.abs(np.log(r)); rg = reg_aresta[ok]
        for k, n in enumerate(nomes):
            mm = rg == k
            if mm.sum() < 50: continue
            v = float(np.percentile(d[mm], 99.5))
            if v > pior.get(n, (0, 0))[0]: pior[n] = (v, f)
    res[nome] = pior
    top = sorted(pior.items(), key=lambda kv: -kv[1][0])[:6]
    print(nome, f"{f0}-{f1}", " | ".join(f"{n} {100*(np.exp(v)-1):.0f}% q{f}" for n, (v, f) in top))
json.dump({k: {n: [v[0], v[1]] for n, v in p.items()} for k, p in res.items()}, open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo/distorcao.json", "w"))
N.animation_data.action = None
