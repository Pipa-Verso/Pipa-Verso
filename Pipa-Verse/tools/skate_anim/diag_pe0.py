import bpy
from mathutils import Matrix, Vector
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
from mathutils.bvhtree import BVHTree
exec(open('D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py', encoding='utf-8').read())
SK = bpy.data.objects['Skate']; M0 = Matrix(SK['SK_M0']); DECK = bpy.data.objects['Skating_Board']
for acao in ('sk_pegar', 'sk_largar'):
    arm.animation_data.action = bpy.data.actions[acao]; SK.animation_data.action = bpy.data.actions[acao + '_skate']
    for f in (0, 8, 22, 30):
        sc.frame_set(f); upd(); n = ((SK.matrix_world @ M0.inverted()).to_3x3() @ UP).normalized()
        vs = _malha(); pp = pe_no_shape(DECK, n, 0.0)
        print(acao, f, {l: (round(v[0] * 1000), round(v[1] * 1000)) for l, v in pp.items()}, "sola mín E/D", round(min(vs[i].z for i in _PE['Left']) * 1000), round(min(vs[i].z for i in _PE['Right']) * 1000), "mm | quadril z", round(PH('Hips').z, 3))
