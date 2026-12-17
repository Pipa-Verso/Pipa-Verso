import bpy
from mathutils import Matrix, Vector
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
SK = bpy.data.objects['Skate']; M0 = Matrix(SK['SK_M0'])
la = (PH('RightForeArm') - PH('RightArm')).length; lb = (PH('RightHand') - PH('RightForeArm')).length
arm.animation_data.action = bpy.data.actions['sk_pegar']; SK.animation_data.action = bpy.data.actions['sk_pegar_skate']
for f in (21, 24, 27, 30, 34, 40):
    sc.frame_set(f); upd(); T = SK.matrix_world @ M0.inverted(); R = T.to_3x3().normalized()
    g = T @ Vector((-0.0792, -0.2297, 0.030)); n = R @ Vector((0, 0, 1)); y = R @ Vector((0, 1, 0))
    pulso = g - n * 0.024 - y * 0.012 - y * 0.55 * 0.075
    d = (pulso - PH('RightArm')).length
    print(f, "ombro→pulso alvo", round(d * 100), "cm | braço", round((la + lb) * 100), "cm | pulso real a", round((PH('RightHand') - pulso).length * 100, 1), "cm do alvo | truck: frente", round((g - ORIG).dot(FWD) * 100), "lado", round((g - ORIG).dot(RIGHT) * 100), "altura", round(g.z * 100))
