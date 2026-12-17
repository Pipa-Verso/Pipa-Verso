import bpy
from mathutils import Matrix
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
exec(open('D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py', encoding='utf-8').read())
SK = bpy.data.objects['Skate']; M0 = Matrix(SK['SK_M0']); DECK = bpy.data.objects['Skating_Board']
arm.animation_data.action = bpy.data.actions['xl_demo']; SK.animation_data.action = bpy.data.actions['xl_demo_skate']
for f in range(340, 352):
    sc.frame_set(f); upd(); n = ((SK.matrix_world @ M0.inverted()).to_3x3() @ UP).normalized()
    pp = pe_no_shape(DECK, n, 0.0); x = corpo_x_obj(DECK)
    print(f"q{f}: pé no shape E {pp['Left'][0]*1000:.0f} D {pp['Right'][0]*1000:.0f} mm | chão E {pp['Left'][1]*1000:.0f} D {pp['Right'][1]*1000:.0f} mm | cruza {x}")
