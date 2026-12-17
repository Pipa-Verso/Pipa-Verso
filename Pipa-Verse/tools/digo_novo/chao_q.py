import bpy
R = bpy.data.objects["Digo_novo_rig"]; P = R.pose.bones; mw = R.matrix_world
for q in range(1, 21):
    bpy.context.scene.frame_set(q)
    print(q, " | ".join(f"{L[0]} torn {100*(mw@P[L+'Foot'].head).z:5.1f} bola {100*(mw@P[L+'ToeBase'].head).z:5.1f} ponta {100*(mw@P[L+'ToeBase'].tail).z:5.1f}" for L in ("Left","Right")))
