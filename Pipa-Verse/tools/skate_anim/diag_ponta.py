import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
arm.animation_data.action = bpy.data.actions['xl_remar']; out=[]
for f in range(4, 18):
    sc.frame_set(f); upd(); out.append((f, round((PH('RightToeBase').z - CHAO)*100,1), round((PH('RightFoot').z - CHAO)*100,1), round(torn_real('Right'))))
print("q, ponta D cm, tornozelo D cm, torn°:", out)
