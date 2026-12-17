# Continuidade: maior salto de rotação (graus) por osso entre o fim do parado e o início do deitar, e passo máximo quadro a quadro.
import bpy, math
arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene
def pose_q(ac, f):
    arm.animation_data.action = bpy.data.actions[ac]; sc.frame_set(f); bpy.context.view_layer.update()
    return {pb.name: (arm.matrix_world @ pb.matrix).to_quaternion() for pb in arm.pose.bones}, {pb.name: (arm.matrix_world @ pb.matrix).translation.copy() for pb in arm.pose.bones}
a, ap = pose_q("on_parado_APROVADA", 0); b, bp = pose_q("on_deitar", 0)
sal = sorted(((min(math.degrees(a[n].rotation_difference(b[n]).angle), 360 - math.degrees(a[n].rotation_difference(b[n]).angle)), round((ap[n] - bp[n]).length * 1000), n) for n in a), reverse=True)[:6]
print("parado q0 → deitar q0 (graus, mm):", [(round(x, 1), m, n) for x, m, n in sal])
pior = (0, "", 0)
prev = None
for f in range(0, 85):
    q, _ = pose_q("on_deitar", f)
    if prev:
        for n in q:
            d = math.degrees(prev[n].rotation_difference(q[n]).angle); d = min(d, 360 - d)
            if d > pior[0]: pior = (d, n, f)
    prev = q
print("deitar: maior giro entre quadros", round(pior[0], 1), "°", pior[1], "q", pior[2])
