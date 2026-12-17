import bpy, math
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
arm.animation_data.action = bpy.data.actions["jg_espreguicar"]
for f in range(0, 125, 6):
    sc.frame_set(f); bpy.context.view_layer.update(); P = arm.pose.bones
    l = arm.matrix_world @ P["Wrist_L_0146"].head; r = arm.matrix_world @ P["Wrist_R_0114"].head; tl = arm.matrix_world @ P["Ankle_L_0222"].head; rt = arm.matrix_world @ P["Root_M_05"].head
    print(f"q{f:3d} punho E {tuple(round(x,3) for x in l)} | punho D {tuple(round(x,3) for x in r)} | tornozelo E {tuple(round(x,3) for x in tl)} | raiz {tuple(round(x,3) for x in rt)}")
