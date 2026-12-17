import bpy, math
arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene; arm.animation_data.action = bpy.data.actions["on_rolar"]
prev = None
for q in range(34, 50):
    sc.frame_set(q); bpy.context.view_layer.update(); P = arm.pose.bones
    om, cot, pu = P["braco.D"].head, P["antebraco.D"].head, P["mao.D"].head
    d = (pu - om).length; L = P["braco.D"].length + P["antebraco.D"].length
    dirb = (cot - om).normalized(); ang = math.degrees(prev.angle(dirb)) if prev else 0; prev = dirb
    print(q, "alcance %.3f/%.3f (%.0f%%)" % (d, L, 100 * d / L), "giro %.1f°" % ang, "cot z %.3f" % cot.z, "punho", tuple(round(x, 3) for x in pu))
