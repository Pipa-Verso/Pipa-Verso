import bpy
R = bpy.data.objects["Digo_novo_rig"]; P = R.pose.bones; mw = R.matrix_world
for q in (43, 47, 51):
    bpy.context.scene.frame_set(q)
    print(q, " | ".join(f"{n}: {tuple(round(x,2) for x in mw @ P[n].head)}" for n in ("LeftArm","LeftForeArm","LeftHand","RightHand")), "ponta E", tuple(round(x,2) for x in mw @ P["LeftHand"].tail))
