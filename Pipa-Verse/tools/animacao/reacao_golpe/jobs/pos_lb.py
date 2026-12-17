import bpy
sc=bpy.context.scene; G=bpy.data.objects["Genies"]; G.animation_data.action=bpy.data.actions["levantar_de_brucos_APROVADA"]; sc.frame_set(0)
W=G.matrix_world; O=W.translation
for b in ("Hips","LeftUpLeg","RightUpLeg","LeftHand","RightHand","LeftFoot","RightFoot","LeftLeg","RightLeg","LeftArm","RightArm"):
    p=W@G.pose.bones[b].head-O; print(b, "frente %.3f lado %.3f z %.3f" % (-p.y, p.x, p.z+O.z))
