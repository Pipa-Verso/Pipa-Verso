exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
from mathutils.bvhtree import BVHTree
G.animation_data.action = bpy.data.actions["xl_t_shove_360"]; SK.animation_data.action = bpy.data.actions["xl_t_shove_360_skate"]
sc.frame_set(14); G.matrix_world = W; upd()
T = SK.matrix_world @ M0.inverted(); Ti = T.inverted()
vs = _malha(); a = BVHTree.FromPolygons(vs, _POLYS)
for o in [o for o in SK.children_recursive if o.type == 'MESH']:
    b = _bvh_obj(o); pares = a.overlap(b)
    if pares:
        donos = {}
        for ia, ib in pares: dn = _DONO[_POLYS[ia][0]]; donos[dn] = donos.get(dn, 0) + 1
        pts = [Ti @ vs[_POLYS[ia][0]] for ia, ib in pares[:200]]
        print(o.name, len(pares), donos, "local médio", tuple(round(sum(p[i] for p in pts) / len(pts), 3) for i in range(3)))
print("pé L local", tuple(round(x, 3) for x in Ti @ PH('LeftFoot')), "ponta", tuple(round(x, 3) for x in Ti @ PH('LeftToeBase')), "folga", folga_pe())
