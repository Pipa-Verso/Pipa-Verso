import bpy, math
arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene
def pq(ac, f):
    arm.animation_data.action = bpy.data.actions[ac]; sc.frame_set(f); bpy.context.view_layer.update()
    return {pb.name: (arm.matrix_world @ pb.matrix).to_quaternion() for pb in arm.pose.bones}
def dif(a, b): return max((min(d, 360 - d), n) for n in a for d in [math.degrees(a[n].rotation_difference(b[n]).angle)])
for A, fa, B, fb in (("on_deitado_APROVADA", 0, "on_rolar", 0), ("on_rolar", 84, "on_de_lado", 0), ("on_de_lado", 143, "on_de_lado", 0), ("on_de_lado", 0, "on_desrolar", 0), ("on_desrolar", 84, "on_deitado_APROVADA", 0)):
    d, n = dif(pq(A, fa), pq(B, fb)); print(f"{A} q{fa} → {B} q{fb}: {d:.1f}° {n}")
for ac in ("on_rolar", "on_de_lado"):
    T = int(bpy.data.actions[ac].frame_end); prev = None; pior = (0, "", 0)
    for f in range(T + 1):
        q = pq(ac, f)
        if prev:
            d, n = dif(prev, q)
            if d > pior[0]: pior = (d, n, f)
        prev = q
    print(ac, "maior giro entre quadros", round(pior[0], 1), pior[1], "q", pior[2])
