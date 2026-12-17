import bpy, math
OBJ_D = "Capivara"
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\distorcao.py", encoding="utf-8").read().replace('if __name__ == "__fila__"', 'if False'))
arm = bpy.data.objects["Capivara_rig"]; g = bpy.data.objects["Capivara"]; sc = bpy.context.scene
J = {"dedosf.E": (2, 12), "dedosf.D": (8, 18), "dedost.E": (14, 24), "dedost.D": (20, 30)}
idx = {n: [v.index for v in g.data.vertices for x in v.groups if g.vertex_groups[x.group].name == n and x.weight > 0.5 and v.co.z < 0.015] for n in J}
for nome in ("cap_deitar", "cap_deitado"):
    ac = bpy.data.actions[nome]; arm.animation_data.action = ac; T = int(ac.frame_end); ant = None; esc = {n: 0 for n in J}; zmin = (1, 0, ""); Q = []; pior = (0, 0, None)
    for f in range(T + 1):
        sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
        P = {n: [me.vertices[i].co.copy() for i in ii] for n, ii in idx.items()}
        for v in g.data.vertices:
            z = me.vertices[v.index].co.z
            if z < zmin[0]: zmin = (z, f, g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name)
        if ant:
            for n, (a, b) in J.items():
                if nome == "cap_deitado" or not (a - 1 <= f <= b + 1): esc[n] = max(esc[n], max((p - q).length for p, q in zip(P[n], ant[n])))
        ant = P; Q.append({pb.name: pb.matrix.to_quaternion() for pb in arm.pose.bones}); g.evaluated_get(dg).to_mesh_clear()
        if f % 4 == 0:
            d = distorcao(("coxa", "perna", "canela", "dedost", "braco", "antebraco", "mao", "dedosf")); c = d["esmagadas<0.6"] + d["esticadas>1.5"]
            if c > pior[0]: pior = (c, f, d)
    pa = (0, "", 0)
    for n in Q[0]:
        for f in range(1, T):
            a, b, c = Q[f - 1][n], Q[f][n], Q[f + 1][n]; d = ((a.inverted() @ b).inverted() @ (b.inverted() @ c)).angle; d = math.degrees(min(d, 2 * math.pi - d))
            if d > pa[0]: pa = (d, n, f)
    print(f"{nome}: deslize fora do passo (mm) {({k: round(v*1000,2) for k,v in esc.items()})} | mais baixo {zmin[0]*1000:.1f} mm q{zmin[1]} {zmin[2]} | pior {pa[0]:.1f}°/q² {pa[1]} q{pa[2]} | deformação pior q{pior[1]} {pior[2]}")
