import bpy
from mathutils.bvhtree import BVHTree
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
SK = bpy.data.objects['Skate']
arm.animation_data.action = bpy.data.actions['sk_ollie']; SK.animation_data.action = bpy.data.actions['sk_ollie_skate']
def bvh():
    dg = bpy.context.evaluated_depsgraph_get(); vs=[]; polys=[]
    for o in SK.children_recursive:
        if o.type != 'MESH' or not o.name.startswith('Skating'): continue
        me = o.evaluated_get(dg).to_mesh(); Mo = o.matrix_world; base = len(vs)
        vs += [Mo @ v.co for v in me.vertices]; polys += [tuple(base + i for i in p.vertices) for p in me.polygons]; o.evaluated_get(dg).to_mesh_clear()
    return BVHTree.FromPolygons(vs, polys)
def sola(l):
    a, b = PH(l + 'Foot'), PH(l + 'ToeBase'); Rf = (W @ P[l + 'Foot'].matrix).to_3x3().normalized() @ RF[l].inverted(); baixo = (Rf @ -UP).normalized()
    return [a + baixo * ANK0[l] + (b - a) * k for k in (0.1, 0.5, 0.9)]
for f in range(9, 18):
    sc.frame_set(f); upd(); arv = bvh(); lin = []
    for l in ('Left', 'Right'):
        ds = []
        for p in sola(l):
            loc, nrm, idx, dist = arv.find_nearest(p, 0.3); ds.append(round(((p - loc).dot(nrm)) * 1000) if loc else None)
        lin.append(f"{l[0]}: calc/meio/ponta {ds} mm")
    print(f"q{f} skate z={(SK.matrix_world.translation.z - CHAO)*100:.1f} cm | " + " | ".join(lin))
