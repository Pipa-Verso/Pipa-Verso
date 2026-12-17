exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
from mathutils.bvhtree import BVHTree
G.animation_data.action = bpy.data.actions["vm_kickflip"]; SK.animation_data.action = bpy.data.actions["vm_kickflip_skate"]
sc.frame_set(14); upd(); nrm = normal_shape()
def det(o=None):
    vs = _malha(); a = BVHTree.FromPolygons(vs, _POLYS); d = {}
    for ia, ib in a.overlap(_bvh_obj(o or DECK)): dn = _DONO[_POLYS[ia][0]]; d[dn] = d.get(dn, 0) + 1
    return d
print("vm f14: folga", {k[0]: round(v*1000,1) for k, v in folga_pe().items()}, "cruza", det(), "dentro", pe_no_shape(DECK, nrm, -10.0))
for k in range(1, 12):
    pe_ao_alvo('Left', PH('LeftFoot') - nrm * 0.001)
    print(" desce", k, "mm: folga L", round(folga_pe()['Left']*1000,1), "cruza", det(), "dentro L", round(pe_no_shape(DECK, nrm, -10.0)['Left'][0]*1000,1))
