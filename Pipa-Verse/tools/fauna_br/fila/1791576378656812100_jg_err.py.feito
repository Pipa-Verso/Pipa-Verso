import bpy
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; MW = arm.matrix_world
arm.animation_data.action = bpy.data.actions["jg_andar"]; prev = None
for f in range(0, 31):
    sc.frame_set(f); bpy.context.view_layer.update(); P = arm.pose.bones
    t = MW @ P["Toes1_L_0223"].head; a = MW @ P["Ankle_L_0222"].head
    if prev: print(f, "dedos E", tuple(round(x, 3) for x in t), "mov %.1f mm" % ((t - prev).length * 1000), "tornozelo z %.3f" % a.z)
    prev = t
