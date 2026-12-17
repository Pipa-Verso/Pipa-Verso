import bpy, math
arm = bpy.data.objects["Gato_rig"]; g = bpy.data.objects["Gato"]; sc = bpy.context.scene
JANELA = {"dedosf.E": (16, 28), "dedosf.D": (24, 36), "dedost.E": (18, 27), "dedost.D": (23, 32)}
idx = {n: [v.index for v in g.data.vertices for x in v.groups if g.vertex_groups[x.group].name == n and x.weight > 0.5 and v.co.z < 0.012] for n in JANELA}
for nome in ("deitar", "deitado"):
    ac = bpy.data.actions[nome]; arm.animation_data.action = ac; T = int(ac.frame_end)
    ant = None; esc = {n: 0 for n in JANELA}; tot = {n: 0 for n in JANELA}; zmin = (1, -1, ""); Q = []
    for f in range(T + 1):
        sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
        P = {n: [me.vertices[i].co.copy() for i in ii] for n, ii in idx.items()}
        for v in g.data.vertices:
            z = me.vertices[v.index].co.z
            if z < zmin[0]: zmin = (z, f, g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else "?")
        if ant:
            for n, jn in JANELA.items():
                d = max((p - q).length for p, q in zip(P[n], ant[n])); tot[n] += d
                if jn is None or not (jn[0] - 1 <= f <= jn[1] + 1): esc[n] = max(esc[n], d)
        ant = P; Q.append({pb.name: pb.matrix.to_quaternion() for pb in arm.pose.bones}); g.evaluated_get(dg).to_mesh_clear()
    pior = (0, "", 0)
    for n in Q[0]:
        rng = range(1, T) if nome == "deitar" else range(T)
        for f in rng:
            a, b, c = Q[(f - 1) % len(Q)][n], Q[f][n], Q[(f + 1) % len(Q)][n]; d = ((a.inverted() @ b).inverted() @ (b.inverted() @ c)).angle; d = math.degrees(min(d, 2 * math.pi - d))
            if d > pior[0]: pior = (d, n, f)
    print(f"{nome}: deslize máx por quadro fora do passo (mm)", {k: round(v * 1000, 2) for k, v in esc.items()}, "| caminho total (mm)", {k: round(v * 1000) for k, v in tot.items()})
    print(f"   mais baixo {zmin[0]*1000:.1f} mm (q{zmin[1]}, {zmin[2]}) | pior aceleração {pior[0]:.1f}°/q² em {pior[1]} q{pior[2]}")
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\distorcao.py", encoding="utf-8").read().replace('if __name__ == "__fila__"', 'if False'))
for nome in ("deitar", "deitado"):
    ac = bpy.data.actions[nome]; arm.animation_data.action = ac; pior = (0, 0, None)
    for f in range(0, int(ac.frame_end) + 1, 2):
        sc.frame_set(f); bpy.context.view_layer.update(); d = distorcao(); c = d["esmagadas<0.6"] + d["esticadas>1.5"]
        if c > pior[0]: pior = (c, f, d)
    print(nome, "deformação máxima das traseiras: q", pior[1], pior[2])
