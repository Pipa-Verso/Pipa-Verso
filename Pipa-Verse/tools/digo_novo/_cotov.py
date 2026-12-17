import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
R.animation_data.action = bpy.data.actions["digo_frustrado"]
bpy.context.scene.frame_set(45)
for L in ("Left", "Right"):
    c = R.matrix_world @ R.pose.bones[f"{L}ForeArm"].head; sx = 1 if L == "Left" else -1
    for v, yaw, pit in (("frente", 0, 5), ("fora", 90 * sx, 5), ("tras", 180, 5), ("baixo", 30 * sx, -45)):
        foto_lib.render(f"77_{L}_{v}", (c.x, c.y, c.z), 0.45, yaw, pit, res=(500, 500))
