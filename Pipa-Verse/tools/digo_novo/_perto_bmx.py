import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import foto_lib; importlib.reload(foto_lib); import bmx_pecas as BP; importlib.reload(BP)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; sc = bpy.context.scene
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = bpy.data.actions["digo_pedalar_sentado_bmx"]
vis = {R.name, M.name, "BMX_Azul"} | {o.name for o in BP.BR.children}
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in vis)
P = "150"
for q in (1, 10, 19, 28):
    sc.frame_set(q); BP.colocar(2 * math.pi * (q - 1) / 36, 0.0); bpy.context.view_layer.update()
    foto_lib.render(f"{P}_q{q:02d}_selim_lado", (0, 0.10, 0.62), 0.55, -90, 5, res=(500, 500))
    foto_lib.render(f"{P}_q{q:02d}_selim_tras", (0, 0.10, 0.62), 0.55, 180, 10, res=(500, 500))
    foto_lib.render(f"{P}_q{q:02d}_pes", (0, -0.05, 0.25), 0.9, -90, 5, res=(500, 500))
    foto_lib.render(f"{P}_q{q:02d}_pes_frente", (0, -0.05, 0.25), 0.9, -20, 10, res=(500, 500))
for t in R.animation_data.nla_tracks: t.mute = False
