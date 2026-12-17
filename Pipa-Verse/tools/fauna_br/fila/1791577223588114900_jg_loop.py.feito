import bpy, math
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; MW = arm.matrix_world
ac = bpy.data.actions[globals().get("AC", "jg_andar")]; arm.animation_data.action = ac; T = int(ac.frame_end)
OS = [pb.name for pb in arm.pose.bones if not any(k in pb.name for k in ("_end",))]
def q(f): sc.frame_set(f); bpy.context.view_layer.update(); return {n: (MW @ arm.pose.bones[n].matrix).to_quaternion() for n in OS}
def dif(a, b): return max((min(d, 360 - d), n) for n in a for d in [math.degrees(a[n].rotation_difference(b[n]).angle)])
print("volta do loop (último → primeiro):", dif(q(T), q(0)))
prev = None; pior = (0, ""); 
for f in range(T + 1):
    c = q(f)
    if prev:
        d = dif(prev, c)
        if d[0] > pior[0]: pior = (round(d[0], 1), d[1], f)
    prev = c
print("maior giro entre quadros:", pior)
