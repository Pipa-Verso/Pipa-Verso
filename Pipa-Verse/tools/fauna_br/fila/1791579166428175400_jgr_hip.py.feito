import bpy, math
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; MW = arm.matrix_world
arm.animation_data.action = bpy.data.actions["jg_rolar"]; prev = None
for f in range(40, 60):
    sc.frame_set(f); bpy.context.view_layer.update(); P = arm.pose.bones
    k = MW @ P["Knee_L_0221"].head; a = MW @ P["Ankle_L_0222"].head; t = MW @ P["Toes1_L_0223"].head
    print(f, "joelho E", tuple(round(x, 3) for x in k), "tornozelo", tuple(round(x, 3) for x in a), "dedos", tuple(round(x, 3) for x in t))
