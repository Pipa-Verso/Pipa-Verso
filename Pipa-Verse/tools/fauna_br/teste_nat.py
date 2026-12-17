import bpy
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fucar_quati.py", encoding="utf-8").read()
exec(src.split("lo, hi = 0.0, 1.0")[0])
arm.animation_data.action = None
for c_ in ([4, 12, -45, -65], [4, 14, -50, -72], [6, 16, -50, -75]):
    PRM.update(dict(zip("ltnh", c_))); pose(1.0, 1.0); P = arm.pose.bones
    d = (P["cabeca"].tail - P["cabeca"].head).normalized(); import math
    print(c_, "focinho", round(boca_z() * 1000), "mm | ângulo do focinho", round(math.degrees(math.atan2(d.z, -d.y))), "° | ombro z", round(P["escapula.E"].tail.z, 3))
