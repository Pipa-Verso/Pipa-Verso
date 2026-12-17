from mathutils import kdtree
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_deitar.py", encoding="utf-8").read())
PE = grupo("Wrist_L", "Finger"); PL = [i for k, ids in GR.items() if ("Finger" in k or "Wrist" in k) and "_L_" in k for i in ids]
PR = [i for k, ids in GR.items() if ("Finger" in k or "Wrist" in k) and "_R_" in k for i in ids]
def vao():
    me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); A = [g.matrix_world @ me.vertices[i].co for i in PL]; B = [g.matrix_world @ me.vertices[i].co for i in PR]
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
    kd = kdtree.KDTree(len(B))
    for i, p in enumerate(B): kd.insert(p, i)
    kd.balance(); r = min((kd.find(p)[2], i, kd.find(p)[1]) for i, p in enumerate(A)); print('   par mais próximo:', dom(g.data.vertices[PL[r[1]]]), tuple(round(x,3) for x in A[r[1]]), '<->', dom(g.data.vertices[PR[r[2]]]), tuple(round(x,3) for x in B[r[2]])); return r[0]
for xp in (0.10, 0.11, 0.12):
    PRM.update(XP=xp, EH=0.0747)
    for _ in range(16):
        pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1); PRM["EH"] += (0.002 - malha_min(ANTE)) * 0.8
    pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1)
    print("XP %.3f EH %.4f → vão %.1f mm | antebraço mín %.1f mm | punhos x %.3f / %.3f" % (xp, PRM["EH"], vao() * 1000, malha_min(ANTE) * 1000, (MW @ P["Wrist_L_0146"].head).x, (MW @ P["Wrist_R_0114"].head).x))
