import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
R = bpy.data.objects["Digo_novo_rig"]
R.animation_data.action = bpy.data.actions["digo_frustrado"]
for q in (25, 51):
    bpy.context.scene.frame_set(q); h = R.matrix_world @ R.pose.bones["Head"].head
    for v, yaw, pit in (("esq", 125, 15), ("dir", -125, 15), ("tras", 180, 30), ("lado_e", 90, 0), ("lado_d", -90, 0)):
        foto_lib.render(f"51_q{q:03d}_{v}", (h.x, h.y + 0.03, h.z + 0.12), 0.55, yaw, pit, res=(600, 600))
