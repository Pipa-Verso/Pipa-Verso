import bpy, math
G = bpy.data.objects["Genies"]; sc = bpy.context.scene
G.animation_data.action = bpy.data.actions["marcha_3_4_chevette"]
def R(b): return (G.matrix_world @ G.pose.bones[b].matrix).to_quaternion()
ant = {}
for q in range(24, 42):
    sc.frame_set(q); s = f"{q}"
    for b in ("RightArm", "RightForeArm", "RightForeArmTwist3Bind", "RightHand"):
        r = R(b)
        if b in ant:
            d = math.degrees(r.rotation_difference(ant[b]).angle); d = 360 - d if d > 180 else d
            s += f"  {b[5:15]} {d:5.1f}"
        ant[b] = r
    print(s)
