exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
from mathutils.bvhtree import BVHTree as _B
for act in ("mn_casper",):
    G.animation_data.action = bpy.data.actions[act]; SK.animation_data.action = bpy.data.actions[act + "_skate"]
    for f in (0, 20, 40):
        sc.frame_set(f); upd(); vs_ = _malha(); Td = SK.matrix_world @ M0.inverted(); Tdi = Td.inverted(); dd = {}
        for o_ in [o for o in SK.children_recursive if o.type == 'MESH']:
            for ia, ib in _B.FromPolygons(vs_, _POLYS).overlap(_bvh_obj(o_)):
                dn = _DONO[_POLYS[ia][0]]
                if 'Left' in dn: dd.setdefault((o_.name, dn), []).append(Tdi @ vs_[_POLYS[ia][0]])
        print(act, f, [(k, len(v), tuple(round(sum(p[i] for p in v) / len(v), 3) for i in range(3))) for k, v in dd.items()], "torn", round(torn_real('Left')), "inv", round(inversao('Left')))
