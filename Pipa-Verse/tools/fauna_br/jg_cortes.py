import bpy, math
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
if bpy.context.screen and bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
OS = [pb for pb in arm.pose.bones if not any(k in pb.name for k in ("Blink", "Tongue", "end"))]
def pose(f):
    sc.frame_set(f); bpy.context.view_layer.update(); return {pb.name: ((arm.matrix_world @ pb.matrix).to_quaternion(), (arm.matrix_world @ pb.matrix).translation.copy()) for pb in OS}
P = [pose(f) for f in range(0, 353)]
def dist(a, b): return max(min(math.degrees(a[n][0].rotation_difference(b[n][0]).angle), 360 - math.degrees(a[n][0].rotation_difference(b[n][0]).angle)) + 100 * (a[n][1] - b[n][1]).length for n in a)
vel = [dist(P[f], P[f + 1]) for f in range(352)]
print("movimento por quadro (a cada 4):", [round(v, 1) for v in vel[::4]])
d0 = [round(dist(P[0], P[f]), 1) for f in range(0, 353, 4)]
print("distância à pose do q0 (a cada 4):", d0)
