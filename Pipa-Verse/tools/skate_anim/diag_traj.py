import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
arm.animation_data.action = bpy.data.actions['sk_largar']; ant = None
for f in range(15, 25):
    sc.frame_set(f); upd(); h = PH('RightHand') - ORIG; e = PH('RightForeArm') - ORIG
    print(f, "mão (frente, lado, alt) cm", round(h.dot(FWD) * 100, 1), round(h.dot(RIGHT) * 100, 1), round(h.z * 100, 1), "| cotovelo", round(e.dot(FWD) * 100, 1), round(e.dot(RIGHT) * 100, 1), round(e.z * 100, 1))
