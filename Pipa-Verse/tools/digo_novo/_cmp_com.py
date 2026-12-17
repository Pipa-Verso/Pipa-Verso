import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
R.animation_data.action = bpy.data.actions["digo_comemorar_APROVADA"]
for q in (20, 26):
    bpy.context.scene.frame_set(q); h = R.matrix_world @ R.pose.bones["Head"].head
    for v, yaw, pit in (("frente", 0, 5), ("lado", 90, 5), ("baixo", 40, -35)):
        foto_lib.render(f"67_q{q}_{v}", (h.x, h.y, h.z - 0.05), 0.9, yaw, pit, res=(500, 500))
    print(q, "cotovelo", tuple(round(c, 2) for c in R.matrix_world @ R.pose.bones["LeftForeArm"].head))
