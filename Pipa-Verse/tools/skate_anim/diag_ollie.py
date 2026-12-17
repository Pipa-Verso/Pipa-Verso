import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
arm.animation_data.action = bpy.data.actions['sk_ollie']; SK = bpy.data.objects['Skate']
zs = []
for f in range(45):
    sc.frame_set(f); upd(); zs.append((f, round((PH('Hips').z - CHAO) * 100, 1), round((PH('LeftFoot').z - CHAO) * 100, 1), round((SK.matrix_world.translation.z - CHAO) * 100, 1), round(bio.medir()['Left_joelho_flex'])))
print("q, quadril cm, tornozelo esq cm, skate cm, joelho esq:"); print(zs)
