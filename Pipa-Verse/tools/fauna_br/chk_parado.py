import bpy, math
arm = bpy.data.objects[globals().get("ARM", "Capivara_rig")]; g = bpy.data.objects[globals().get("OBJ", "Capivara")]; sc = bpy.context.scene
ac = bpy.data.actions[globals().get("ACAO", "parado")]; arm.animation_data.action = ac; T = int(ac.frame_end) + 1
PATAS = ("dedosf.E", "dedosf.D", "dedost.E", "dedost.D")
idx = {n: [v.index for v in g.data.vertices for x in v.groups if g.vertex_groups[x.group].name == n and x.weight > 0.5] for n in PATAS}
P0 = None; mv = {n: 0 for n in PATAS}; zmin = 1; Q = []
for f in range(T + 1):
    sc.frame_set(f % T); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    P = {n: [me.vertices[i].co.copy() for i in ii] for n, ii in idx.items()}
    if P0 is None: P0 = P
    for n in PATAS: mv[n] = max(mv[n], max((a - b).length for a, b in zip(P[n], P0[n]))); zmin = min(zmin, min(p.z for p in P[n]))
    Q.append({pb.name: pb.matrix.to_quaternion() for pb in arm.pose.bones}); g.evaluated_get(dg).to_mesh_clear()
print("patas: maior deslocamento (mm)", {n: round(v * 1000, 2) for n, v in mv.items()}, "| mais baixo", round(zmin * 1000, 1), "mm")
pior = (0, "", 0)
for n in Q[0]:
    for f in range(T):
        a, b, c = Q[(f - 1) % T][n], Q[f][n], Q[(f + 1) % T][n]; d = ((a.inverted() @ b).inverted() @ (b.inverted() @ c)).angle; d = math.degrees(min(d, 2 * math.pi - d))
        if d > pior[0]: pior = (d, n, f)
print("pior aceleração angular %.1f°/q² em %s q%d" % pior)
