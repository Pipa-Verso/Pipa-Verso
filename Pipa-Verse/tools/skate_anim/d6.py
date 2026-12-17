exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
MS = [o for o in SK.children_recursive if o.type == 'MESH']
G.animation_data.action = bpy.data.actions['mn_darkslide']; SK.animation_data.action = bpy.data.actions['mn_darkslide_skate']
N = int(bpy.data.actions['mn_darkslide'].frame_range[1]) + 1; res = []
for f in range(N):
    sc.frame_set(f); upd(); x = {}
    for o in MS[1:]:
        for k, v in corpo_x_obj(o).items(): x[o.name + ':' + k] = v
    if x: res.append((f, x))
print(len(res), res[:3], res[-2:])
sc.frame_set(res[0][0] if res else 0); upd()
T = SK.matrix_world @ M0.inverted(); Ti = T.inverted()
for l in ('Left', 'Right'): print(l, "tornozelo no shape (local)", tuple(round(c, 3) for c in Ti @ PH(l + 'Foot')), "joelho", tuple(round(c, 3) for c in Ti @ PH(l + 'Leg')))
