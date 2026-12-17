import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = bpy.data.actions["digo_montar_bmx"]
out = []
for f in range(1, 47, 2):
    sc.frame_set(f); out.append(f"{f - 1}: E {tornozelo_graus('Left'):.0f}° D {tornozelo_graus('Right'):.0f}° | pé D z {cab('RightFoot').z:.2f}")
print("\n".join(out))
for t in R.animation_data.nla_tracks: t.mute = False
