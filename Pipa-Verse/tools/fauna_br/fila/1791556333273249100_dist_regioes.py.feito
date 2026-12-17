# Distorção por região em TODOS os quadros da ação (arestas pose/repouso). Mostra o pior quadro de cada região.
import bpy
OBJ = globals().get("OBJ", "Quati"); ARMN = globals().get("ARMN", "Quati_rig"); ACAO = globals().get("ACAO", "qt_andar")
g = bpy.data.objects[OBJ]; arm = bpy.data.objects[ARMN]; ac = bpy.data.actions[ACAO]; arm.animation_data.action = ac; sc = bpy.context.scene
REG = {"pata_tras": ("coxa", "perna", "canela", "dedost"), "pata_frente": ("escapula", "braco", "antebraco", "mao", "dedosf"),
       "quadril_rabo": ("pelve", "rabo1", "rabo2"), "rabo": ("rabo3", "rabo4", "rabo5", "rabo6"), "corpo": ("lombar", "torax"), "cabeca": ("pescoco", "cabeca")}
dom = {v.index: (g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name.split(".")[0] if v.groups else "") for v in g.data.vertices}
arestas = {r: [(e.vertices[0], e.vertices[1], (g.data.vertices[e.vertices[0]].co - g.data.vertices[e.vertices[1]].co).length) for e in g.data.edges if dom[e.vertices[0]] in p or dom[e.vertices[1]] in p] for r, p in REG.items()}
pior = {r: (0, 0, 0, 0, 9, 0) for r in REG}
for f in range(int(ac.frame_range[0]), int(ac.frame_range[1]) + 1):
    sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    for r, lst in arestas.items():
        rs = [(me.vertices[a].co - me.vertices[b].co).length / l0 for a, b, l0 in lst if l0 > 1e-6]
        est = sum(1 for x in rs if x > 1.5); ama = sum(1 for x in rs if x < 0.6)
        if est + ama > pior[r][0] or (est + ama == pior[r][0] == 0 and max(rs) > pior[r][5]): pior[r] = (est + ama, f, est, ama, min(rs), max(rs))
    g.evaluated_get(dg).to_mesh_clear()
for r, (c, f, est, ama, mn, mx) in pior.items(): print(f"{r:13s} pior q{f:3d}: esticadas>1,5 {est:4d} amassadas<0,6 {ama:4d} | min {mn:.2f} máx {mx:.2f}")
