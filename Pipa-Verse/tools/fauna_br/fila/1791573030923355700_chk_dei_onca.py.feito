import bpy, math
g = bpy.data.objects["Onca"]; arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene
E = [(e.vertices[0], e.vertices[1], (g.data.vertices[e.vertices[0]].co - g.data.vertices[e.vertices[1]].co).length) for e in g.data.edges]
for nome in ("on_deitar", "on_deitado"):
    ac = bpy.data.actions[nome]; arm.animation_data.action = ac; T = int(ac.frame_end); zmin = (1, 0); ruim = (0, 0, 0); Q = []
    for f in range(0, T + 1):
        sc.frame_set(f); bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        z = min(v.co.z for v in me.vertices)
        if z < zmin[0]: zmin = (z, f)
        if f % 3 == 0:
            rs = [(me.vertices[a].co - me.vertices[b].co).length / l0 for a, b, l0 in E if l0 > 1e-6]; n = sum(1 for r in rs if r > 1.5 or r < 0.6)
            if n > ruim[0]: ruim = (n, f, round(max(rs), 2))
        Q.append({pb.name: pb.matrix.to_quaternion() for pb in arm.pose.bones}); g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
    pa = (0, "", 0)
    for n in Q[0]:
        for f in range(1, len(Q) - 1):
            a, b, c = Q[f - 1][n], Q[f][n], Q[f + 1][n]; d = ((a.inverted() @ b).inverted() @ (b.inverted() @ c)).angle; d = math.degrees(min(d, 2 * math.pi - d))
            if d > pa[0]: pa = (d, n, f)
    print(f"{nome}: mais baixo {zmin[0]*1000:.1f} mm q{zmin[1]} | ruins pior {ruim} | tranco {pa[0]:.1f}°/q² {pa[1]} q{pa[2]}")
