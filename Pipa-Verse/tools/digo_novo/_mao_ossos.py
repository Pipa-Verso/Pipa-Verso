import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None
for pb in R.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
R.show_in_front = True; R.data.display_type = 'STICK'
for L in ("Left", "Right"):
    h = R.matrix_world @ R.pose.bones[f"{L}Hand"].head; s = 1 if L == "Left" else -1
    for v, yaw, pit in (("cima", 0, 89), ("baixo", 0, -89)):
        foto_lib.foto_ossos(f"91_{L}_{v}", (h.x + 0.09 * s, h.y, h.z), 0.30, yaw, pit, alfa=0.45)
