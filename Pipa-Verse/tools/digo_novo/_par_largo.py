import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import foto_lib; importlib.reload(foto_lib); import bmx_pecas as BP; importlib.reload(BP)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; sc = bpy.context.scene
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = bpy.data.actions["digo_parado_bmx"]; sc.frame_set(1); BP.colocar(-1.2, 26.0); bpy.context.view_layer.update()
print("BMX matriz", [round(x, 3) for x in BP.BR.matrix_world.to_euler()], "pé E", [round(x, 3) for x in R.matrix_world @ R.pose.bones["LeftToeBase"].head])
vis = {R.name, M.name, "BMX_Azul"} | {o.name for o in BP.BR.children}
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in vis)
for v, yaw, pit in (("frente", 0, 3), ("diag", 40, 10), ("tras", 180, 5)):
    foto_lib.render(f"125_{v}", (0.15, -0.15, 0.5), 2.4, yaw, pit, res=(600, 600))
for t in R.animation_data.nla_tracks: t.mute = False
