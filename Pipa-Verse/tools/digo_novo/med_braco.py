import bpy
R = bpy.data.objects["Digo_novo_rig"]; P = R.pose.bones; mw = R.matrix_world
bpy.context.scene.frame_set(26)
for n in ("RightShoulder","RightArm","RightForeArm","RightHand"):
    h = mw @ P[n].head; t = mw @ P[n].tail; d = (t-h).normalized()
    print(n, "cabeça", tuple(round(x,3) for x in h), "dir", tuple(round(x,2) for x in d))
