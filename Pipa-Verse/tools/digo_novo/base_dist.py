import bpy, numpy as np
def incluir(l):
    for c in l.children:
        if c.name in ("Digo",): c.exclude = False
        incluir(c)
incluir(bpy.context.view_layer.layer_collection)
G = bpy.data.objects["Genies"]
gm = max((o for o in bpy.data.objects if o.type == 'MESH' and o.find_armature() == G), key=lambda o: len(o.data.vertices))
CASOS = [("Genies", G, gm), ("Digo antigo", bpy.data.objects["Digo_genies"], bpy.data.objects["Digo_corpo"]), ("Digo novo", bpy.data.objects["Digo_novo_genies"], bpy.data.objects["Digo_novo_corpo"])]
for nome, A, C in CASOS:
    for o in (A, C): o.hide_set(False)
    me = C.data; ed = np.empty(len(me.edges) * 2, dtype=np.int64); me.edges.foreach_get("vertices", ed); ed = ed.reshape(-1, 2)
    def coords():
        ev = C.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = ev.to_mesh(); a = np.empty(len(m.vertices) * 3); m.vertices.foreach_get("co", a); ev.to_mesh_clear(); return a.reshape(-1, 3)
    A.animation_data_create(); A.animation_data.action = None
    for pb in A.pose.bones: pb.matrix_basis.identity()
    bpy.context.view_layer.update(); c0 = coords(); L0 = np.linalg.norm(c0[ed[:, 0]] - c0[ed[:, 1]], axis=1); ok = L0 > 1e-4
    ac = bpy.data.actions["andar"]; A.animation_data.action = ac
    if A.animation_data.action_slot is None and len(ac.slots): A.animation_data.action_slot = ac.slots[0]
    z = (c0[ed[ok, 0], 2] + c0[ed[ok, 1], 2]) / 2 - c0[:, 2].min(); H = c0[:, 2].max() - c0[:, 2].min()
    pior = {}
    for f in range(1, 33, 2):
        bpy.context.scene.frame_set(f); c = coords()
        d = 100 * (np.exp(np.abs(np.log(np.linalg.norm(c[ed[ok, 0]] - c[ed[ok, 1]], axis=1) / L0[ok]))) - 1)
        for rn, m in (("pés", z < 0.09 * H), ("pernas", (z >= 0.09 * H) & (z < 0.42 * H)), ("quadril", (z >= 0.42 * H) & (z < 0.6 * H)), ("tronco", (z >= 0.6 * H) & (z < 0.8 * H)), ("cabeça", z >= 0.8 * H)):
            pior[rn] = max(pior.get(rn, 0), np.percentile(d[m], 95))
    print(f"{nome:12s} arestas {ok.sum():7d} | " + " | ".join(f"{k} {v:4.0f}%" for k, v in pior.items()))
    A.animation_data.action = None
