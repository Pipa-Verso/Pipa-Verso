import bpy
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
arm.animation_data.action = bpy.data.actions["jg_parado_a_APROVADA"]; sc.frame_set(0); bpy.context.view_layer.update(); MW = arm.matrix_world
for n in ("Root_M_05", "Spine1_M_06", "Spine2_M_07", "Spine3_M_08", "Chest_M_09", "Neck_M_010", "Neck1_M_011", "Neck2_M_012", "Head_M_013", "Jaw_M_042",
          "Scapula_L_0143", "Shoulder_L_0144", "Elbow_L_0145", "Wrist_L_0146", "Fingers1_L_0147", "Fingers2_L_0148", "ShoulderFix01_L_0170",
          "Hip_L_0220", "Knee_L_0221", "Ankle_L_0222", "Toes1_L_0223", "Toes2_L_0224", "Tail0_M_0208", "Tail7_M_0209", "Tail12_M_0214", "Tail16_M_0218", "Ear1_L_0103", "Breath1_L_0174"):
    pb = arm.pose.bones[n]; h = MW @ pb.head; t = MW @ pb.tail
    print(f"{n:22s} pai {pb.parent.name if pb.parent else '-':18s} cab {tuple(round(x,3) for x in h)} ponta {tuple(round(x,3) for x in t)} comp {round((t-h).length,3)}")
