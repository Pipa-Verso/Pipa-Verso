exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
from mathutils.bvhtree import BVHTree
G.animation_data.action = bpy.data.actions["xl_t_kickflip"]; SK.animation_data.action = bpy.data.actions["xl_t_kickflip_skate"]
sc.frame_set(14); G.matrix_world = W; upd(); nrm = normal_shape()
def det():
    vs = _malha(); a = BVHTree.FromPolygons(vs, _POLYS); d = {}
    for ia, ib in a.overlap(_bvh_obj(DECK)): dn = _DONO[_POLYS[ia][0]]; d[dn] = d.get(dn, 0) + 1
    return d
print("antes", det(), "torn", round(torn_real('Left')))
tb = P['LeftToeBase']; m0 = tb.matrix.copy(); dirt = (PT('LeftToeBase') - PH('LeftToeBase')).normalized(); eixo = nrm.cross(dirt).normalized()
for ang in (10, 20, 30, -10, -20, -30):
    tb.matrix = m0; upd(); girar_em(tb, Wi.to_3x3() @ eixo, rad(ang)); print(ang, det(), "ponta z rel", round((PT('LeftToeBase') - PH('LeftToeBase')).dot(nrm), 3))
tb.matrix = m0; upd()
for d_ in (0.004, 0.008, 0.012):
    rp = (W @ P['LeftFoot'].matrix).to_3x3().normalized()
    for nome_, v in (("calcanhar sobe", None),):
        pass
print("dedos ponta local", [round(x,3) for x in (SK.matrix_world @ M0.inverted()).inverted() @ PT('LeftToeBase')])
