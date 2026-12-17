import bpy
from mathutils import Matrix
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
from mathutils.bvhtree import BVHTree
exec(open('D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py', encoding='utf-8').read())
SK = bpy.data.objects['Skate']; DECK = bpy.data.objects['Skating_Board']
arm.animation_data.action = bpy.data.actions['sk_pegar']; SK.animation_data.action = bpy.data.actions['sk_pegar_skate']
for f in (20, 21, 24, 26, 28, 29):
    sc.frame_set(f); upd(); vs = _malha(); a = BVHTree.FromPolygons(vs, _POLYS); b = _bvh_obj(DECK); cont = {}
    for ia, ib in a.overlap(b):
        dn = _DONO[_POLYS[ia][0]]; cont[dn] = cont.get(dn, 0) + 1
    print(f, sorted(cont.items(), key=lambda x: -x[1])[:5])
