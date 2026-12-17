import bpy, sys, importlib, math, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); import digo_bmx_base as B; importlib.reload(B); from digo_bmx_base import *
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = bpy.data.actions["digo_pedalar_sentado_bmx"]; bpy.context.scene.frame_set(1)
co, no = malha_atual(); g = L_._grupos(); dom = g["dom"]
print("rig mw:", [round(x, 3) for x in R.matrix_world.to_translation()], R.matrix_world.to_scale(), "| malha mw:", [round(x, 3) for x in M.matrix_world.to_translation()], M.matrix_world.to_scale(), "parent", M.parent.name if M.parent else None)
for b in ("Hips", "LeftFoot", "LeftToeBase", "LeftHand"):
    i = np.nonzero(dom == b)[0]; print(b, "osso", [round(x, 3) for x in cab(b)], "malha centro", co[i].mean(0).round(3), "z min", co[i, 2].min().round(3))
print("pedal E (th=0)", [round(x, 3) for x in pedal("Left", 0)], "manopla E", [round(x, 3) for x in MANOPLA["Left"]])
print("BMX_Azul mw", [round(x, 3) for x in bpy.data.objects["BMX_Azul"].matrix_world.to_translation()], "Grip", [round(x, 3) for x in bpy.data.objects["Grip"].matrix_world.to_translation()], "Pedal", [round(x, 3) for x in bpy.data.objects["Pedal"].matrix_world.to_translation()])
for t in R.animation_data.nla_tracks: t.mute = False
