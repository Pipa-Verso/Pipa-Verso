import bpy
from mathutils import Matrix, Vector
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
SK = bpy.data.objects['Skate']; M0 = Matrix(SK['SK_M0'])
print("FWD", tuple(round(x, 2) for x in FWD), "RIGHT", tuple(round(x, 2) for x in RIGHT))
print("dedos (ponta - tornozelo) dir", tuple(round(x, 3) for x in (PH('RightToeBase') - PH('RightFoot'))))
print("mão dir - mão esq", tuple(round(x, 3) for x in (PH('RightHand') - PH('LeftHand'))))
arm.animation_data.action = bpy.data.actions['sk_pegar']; SK.animation_data.action = bpy.data.actions['sk_pegar_skate']; sc.frame_set(0); upd()
T = SK.matrix_world @ M0.inverted(); c = T @ Vector((-0.079, -0.023, 0)); nose = T @ Vector((-0.079, -0.429, 0.05))
print("centro do shape - ORIG", tuple(round(x, 3) for x in (c - ORIG)), "| nose - centro", tuple(round(x, 3) for x in (nose - c)))
print("pé dir q0", tuple(round(x, 3) for x in (PH('RightFoot') - ORIG)))
