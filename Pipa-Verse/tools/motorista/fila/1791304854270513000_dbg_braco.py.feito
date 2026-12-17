import bpy, math
G = bpy.data.objects["Genies"]; sc = bpy.context.scene
G.animation_data.action = bpy.data.actions["marcha_1_2_chevette"]
def P(b): return G.matrix_world @ G.pose.bones[b].head
ant = None
for q in range(3, 40):
    sc.frame_set(q)
    el = P("RightForeArm"); mao = P("RightHand"); r = (G.matrix_world @ G.pose.bones["RightHand"].matrix).to_quaternion()
    s = f"{q} cotovelo {tuple(round(x, 3) for x in el)} punho {tuple(round(x, 3) for x in mao)}"
    if ant: s += f"  mão girou {math.degrees(r.rotation_difference(ant).angle):.1f}°"
    ant = r; print(s)
