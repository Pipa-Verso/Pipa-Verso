import bpy, collections
g = bpy.data.objects[globals().get("OBJ_B", "Tatu")]; arm = bpy.data.objects[globals().get("OBJ_B", "Tatu") + "_rig"]; Bn = arm.data.bones; sc = bpy.context.scene
PERNAS = [f"{b}.{l}" for b in ("braco", "antebraco", "mao", "dedosf", "coxa", "perna", "canela", "dedost") for l in "ED"]
def dseg(p, a, b): ab = b - a; t = max(0, min(1, (p - a).dot(ab) / ab.length_squared)); return (a + ab * t - p).length
def dperna(p): return min(dseg(p, Bn[n].head_local, Bn[n].tail_local) for n in PERNAS)
LIM = globals().get("LIM_B", (0.07, -0.29, -0.04, 0.10))
BAR = [v.index for v in g.data.vertices if abs(v.co.x) < LIM[0] and LIM[1] < v.co.y < LIM[2] and v.co.z < LIM[3] and dperna(v.co) > 0.020]
def medir(ac_nome):
    ac = bpy.data.actions[ac_nome]; arm.animation_data.action = ac; S = set(BAR)
    E = [(a, b, (g.data.vertices[a].co - g.data.vertices[b].co).length) for a, b in (e.vertices for e in g.data.edges) if a in S and b in S]
    pior = (0, 0, 0, 0)
    for f in range(int(ac.frame_range[0]), int(ac.frame_range[1]) + 1):
        sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
        rs = [(me.vertices[a].co - me.vertices[b].co).length / l0 for a, b, l0 in E if l0 > 1e-6]; ruins = sum(1 for r in rs if r > 1.25 or r < 0.8)
        if ruins >= pior[0]: pior = (ruins, f, round(max(rs), 2), round(min(rs), 2))
        g.evaluated_get(dg).to_mesh_clear()
    return pior
