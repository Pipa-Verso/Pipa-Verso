ACAO="levantar_de_brucos_APROVADA"; QS=(0,10)
import bpy
sc=bpy.context.scene; G=bpy.data.objects["Genies"]; G.animation_data.action=bpy.data.actions[ACAO]
W=G.matrix_world; P=lambda b:(W@G.pose.bones[b].head); O=W.translation
for f in QS:
    sc.frame_set(f)
    print(f, " ".join(f"{b}:{(P(b)-O).y*-1:+.2f}/{P(b).z:.2f}" for b in ("Hips","Spine2","Head","RightArm","RightForeArm","RightHand","LeftArm","LeftForeArm","LeftHand","RightLeg","LeftLeg","RightFoot","LeftFoot")))
