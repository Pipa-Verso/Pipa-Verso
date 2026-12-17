import bpy
from mathutils import Matrix
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
from mathutils.bvhtree import BVHTree
exec(open('D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py', encoding='utf-8').read())
SK = bpy.data.objects['Skate']; DECK = bpy.data.objects['Skating_Board']
for acao, f in (('sk_pegar', 24), ('sk_largar', 10)):
    arm.animation_data.action = bpy.data.actions[acao]; SK.animation_data.action = bpy.data.actions[acao + '_skate']; sc.frame_set(f); upd()
    vs = _malha(); a = BVHTree.FromPolygons(vs, _POLYS); b = _bvh_obj(DECK); cont = {}
    for ia, ib in a.overlap(b):
        dn = _DONO[_POLYS[ia][0]]; cont[dn] = cont.get(dn, 0) + 1
    print(acao, f, sorted(cont.items(), key=lambda x: -x[1])[:6])
