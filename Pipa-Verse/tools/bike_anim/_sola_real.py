import bpy
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; C = bpy.data.objects["Default"]
GR = {g.index: g.name for g in C.vertex_groups}
VPE = {l: [v.index for v in C.data.vertices if v.groups and GR[max(v.groups, key=lambda x: x.weight).group].startswith((l + "Foot", l + "Toe"))] for l in ("Left", "Right")}
PED = {"Left": bpy.data.objects["Pedal"], "Right": bpy.data.objects["Pedal.001"]}
for acao in ("pedalar_bmx_APROVADA", "pedalar_bmx_sprint"):
    G.animation_data.action = bpy.data.actions[acao]
    pior = {l: 9.0 for l in PED}; maisperto = {l: 9.0 for l in PED}
    for fr in range(0, 36, 2):
        sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
        me = C.evaluated_get(dg).to_mesh(); M = C.matrix_world
        for l, p in PED.items():
            bvh = BVHTree.FromObject(p, dg); Mi = p.matrix_world.inverted()
            dmin = 9.0
            for i in VPE[l]:
                w = M @ me.vertices[i].co; loc, nor, idx, d = bvh.find_nearest(Mi @ w)
                if loc is None or d > 0.03: continue
                dentro = (Mi @ w - loc).dot(nor) < 0
                dmin = min(dmin, -d if dentro else d)
            if dmin < 9: pior[l] = min(pior[l], dmin); maisperto[l] = min(maisperto[l], abs(dmin))
        C.evaluated_get(dg).to_mesh_clear()
    print(acao, "sola × malha do pedal (mm, − = dentro): E", round(pior["Left"] * 1000, 1), "D", round(pior["Right"] * 1000, 1))
G.animation_data.action = bpy.data.actions["pedalar_bmx_sprint"]
