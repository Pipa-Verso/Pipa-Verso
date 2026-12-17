import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
R = bpy.data.objects["Digo_novo_rig"]
P = globals().get("PREF_O", "65")
for L in ("Left", "Right"):
    a = R.matrix_world @ R.pose.bones[f"{L}Arm"].head; sx = 1 if L == "Left" else -1
    for v, yaw, pit in (("frente", 0, 5), ("lado", 90 * sx, 5), ("tras", 180, 5), ("baixo", 40 * sx, -35)):
        foto_lib.render(f"{P}_{L}_{v}", (a.x, a.y, a.z), 0.5, yaw, pit, res=(500, 500))
