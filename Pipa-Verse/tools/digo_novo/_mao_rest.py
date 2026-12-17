import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
R.animation_data.action = None
for t in R.animation_data.nla_tracks: t.mute = True
for pb in R.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
h = R.matrix_world @ R.pose.bones["LeftHand"].head
c = (h.x + 0.08, h.y, h.z)
for v, yaw, pit in (("cima", 0, 89), ("frente", 0, 0), ("baixo", 0, -89), ("ponta", 90, 0)):
    foto_lib.render(f"90_maoE_{v}", c, 0.32, yaw, pit, res=(700, 700))
for t in R.animation_data.nla_tracks: t.mute = False
