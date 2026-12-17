import math
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\lzG.py", encoding="utf-8").read())
P = arm.pose.bones
for n in ("braco.E", "antebraco.E", "mao.E", "coxa.E", "perna.E", "canela.E"):
    d0 = (arm.data.bones[n].tail_local - arm.data.bones[n].head_local).normalized(); d1 = (P[n].tail - P[n].head).normalized()
    pa = arm.data.bones[n].parent.name; e0 = (arm.data.bones[pa].tail_local - arm.data.bones[pa].head_local).normalized(); e1 = (P[pa].tail - P[pa].head).normalized()
    print(n, "ângulo com o pai: repouso", round(math.degrees(d0.angle(e0)), 1), "pose", round(math.degrees(d1.angle(e1)), 1), "| quat", tuple(round(x, 2) for x in P[n].rotation_quaternion))
