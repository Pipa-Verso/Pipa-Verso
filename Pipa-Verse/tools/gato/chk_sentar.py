import bpy, math
arm = bpy.data.objects["Gato_rig"]; g = bpy.data.objects["Gato"]; sc = bpy.context.scene
JANELA = {"dedosf.E": (20, 28), "dedosf.D": (25, 33), "dedost.E": (3, 12), "dedost.D": (8, 17)}
idx = {n: [v.index for v in g.data.vertices for x in v.groups if g.vertex_groups[x.group].name == n and x.weight > 0.5 and v.co.z < 0.012] for n in JANELA}
for nome in ("sentar", "sentado"):
    ac = bpy.data.actions[nome]; arm.animation_data.action = ac; T = int(ac.frame_end)
    ant = None; esc = {n: 0 for n in JANELA}; zmin = (1, -1, ""); Q = []
    for f in range(T + 1):
        sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
        P = {n: [me.vertices[i].co.copy() for i in ii] for n, ii in idx.items()}
        for v in g.data.vertices:
            z = me.vertices[v.index].co.z
            if z < zmin[0]: zmin = (z, f, g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else "?")
        if ant:
            for n in JANELA:
                a, b = JANELA[n]
                if nome == "sentado" or not (a - 1 <= f <= b + 1): esc[n] = max(esc[n], max((p - q).length for p, q in zip(P[n], ant[n])))
        ant = P; Q.append({pb.name: pb.matrix.to_quaternion() for pb in arm.pose.bones}); g.evaluated_get(dg).to_mesh_clear()
    pior = (0, "", 0)
    for n in Q[0]:
        for f in range(1, T):
            a, b, c = Q[f - 1][n], Q[f][n], Q[f + 1][n]; d = ((a.inverted() @ b).inverted() @ (b.inverted() @ c)).angle; d = math.degrees(min(d, 2 * math.pi - d))
            if d > pior[0]: pior = (d, n, f)
    print(f"{nome}: patas paradas — maior deslize por quadro (mm)", {k: round(v * 1000, 2) for k, v in esc.items()})
    print(f"   ponto mais baixo da malha {zmin[0]*1000:.1f} mm (q{zmin[1]}, {zmin[2]}) | pior aceleração {pior[0]:.1f}°/q² em {pior[1]} q{pior[2]}")
