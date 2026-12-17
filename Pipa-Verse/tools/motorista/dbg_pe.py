import bpy, math
G = bpy.data.objects["Genies"]; sc = bpy.context.scene
G.animation_data.action = bpy.data.actions["marcha_1_2_chevette"]
def P(b): return G.matrix_world @ G.pose.bones[b].head
for q in range(0, 43, 2):
    sc.frame_set(q)
    cn = (P("LeftFoot") - P("LeftLeg")).normalized(); f = (P("LeftToeBase") - P("LeftFoot")).normalized()
    print(q, "ang canela-pé %.1f" % math.degrees(cn.angle(f)), "pé incl %.1f" % math.degrees(math.asin(f.z)), "tornozelo z %.3f" % P("LeftFoot").z, "bola", tuple(round(x, 3) for x in P("LeftToeBase")))
