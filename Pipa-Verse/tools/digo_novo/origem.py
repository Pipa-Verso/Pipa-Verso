import bpy, math
for a in ("andar", "idle_peso", "andar_cmu", "acenar"):
    us = [o.name for o in bpy.data.objects if o.animation_data and (o.animation_data.action and o.animation_data.action.name == a)]
    print(a, "usuários", bpy.data.actions[a].users, us)
R = {n: bpy.data.objects[n] for n in ("npc_rig", "Digo_rig", "Genies") if n in bpy.data.objects}
for n, o in R.items(): print(n, len(o.data.bones), "ossos", [b.name for b in o.data.bones][:6])
def ang(a, b): q = a.to_quaternion().rotation_difference(b.to_quaternion()); return math.degrees(2 * math.acos(min(1, abs(q.w))))
for b in ("Hips", "Spine", "LeftArm", "LeftForeArm", "LeftUpLeg", "LeftLeg", "LeftFoot"):
    m = {n: (o.matrix_world.to_3x3() @ o.data.bones[b].matrix_local.to_3x3()).normalized() for n, o in R.items() if b in o.data.bones}
    print(b, " | ".join(f"{x}-{y}: {ang(m[x], m[y]):.0f}°" for x, y in (("npc_rig", "Digo_rig"), ("npc_rig", "Genies"), ("Digo_rig", "Genies")) if x in m and y in m))
