import bpy
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; MW = arm.matrix_world
N = ("Ankle_L_0222", "Toes1_L_0223", "MiddleToe1_L_0231", "MiddleToe2_L_0232", "MiddleToe4_L_0234", "Wrist_L_0146", "Fingers1_L_0147", "MiddleFinger1_L_0155", "MiddleFinger4_L_0158")
def pos(ac, f):
    arm.animation_data.action = bpy.data.actions[ac]; sc.frame_set(f); bpy.context.view_layer.update()
    return {n: (MW @ arm.pose.bones[n].head, (MW @ arm.pose.bones[n].matrix).to_quaternion(), arm.pose.bones[n].rotation_quaternion.copy(), arm.pose.bones[n].location.copy()) for n in N}
a = pos("jg_parado_a_APROVADA", 0); b = pos("jg_andar", 5)
for n in N:
    print(n, "neutro", tuple(round(x, 3) for x in a[n][0]), "andar", tuple(round(x, 3) for x in b[n][0]), "| loc neutro", tuple(round(x, 3) for x in a[n][3]), "loc andar", tuple(round(x, 3) for x in b[n][3]))
