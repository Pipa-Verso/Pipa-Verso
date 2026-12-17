import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
arm.animation_data.action = bpy.data.actions['sk_ollie']; SK = bpy.data.objects['Skate']
out = []
for f in list(range(9, 17)) + list(range(26, 33)):
    sc.frame_set(f); upd(); p = PH('LeftFoot'); k = PH('LeftLeg')
    out.append((f, round(p.x*100,1), round(p.y*100,1), round((p.z-CHAO)*100,1), '|', round((k.z-CHAO)*100,1), round((SK.matrix_world.translation.z-CHAO)*100,1)))
print("q, pé esq x y z (cm), | joelho z, skate z:"); print(out)
