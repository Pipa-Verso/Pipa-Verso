import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
R = bpy.data.objects["Digo_novo_rig"]
R.animation_data.action = bpy.data.actions["digo_pipa_parado"]; bpy.context.scene.frame_set(1)
c = (R.matrix_world @ R.pose.bones["RightHand"].head + R.matrix_world @ R.pose.bones["LeftHand"].head) / 2
for v, yaw, pit in (("frente", 0, 10), ("dir", -60, 15), ("cima", 20, 60), ("esq", 70, 10)):
    foto_lib.render(f"80m_{v}", (c.x, c.y, c.z), 0.6, yaw, pit, res=(500, 500))
