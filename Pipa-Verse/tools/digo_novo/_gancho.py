import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None; zera(); co, _ = malha_atual()
m = (np.abs(co[:, 0]) < 0.025) & (co[:, 2] > 0.2) & (co[:, 2] < 0.8)
print("em pé: quadril (osso)", round(cab("Hips").z, 3), "gancho (pele mais baixa entre as pernas)", round(float(co[m, 2].min()), 3), "sola", round(float(co[:, 2].min()), 3))
R.animation_data.action = bpy.data.actions["digo_pedalar_sentado_bmx"]; bpy.context.scene.frame_set(1); co, _ = malha_atual()
m = (np.abs(co[:, 0]) < 0.025) & (co[:, 2] > 0.2) & (co[:, 2] < 0.9) & (co[:, 1] > -0.1)
print("pedalando: gancho", round(float(co[m, 2].min()), 3), "em y", round(float(co[m][np.argmin(co[m, 2]), 1]), 3))
fr = bpy.data.objects["Frameset"]; me = fr.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); W = fr.matrix_world
pts = np.array([W @ v.co for v in me.vertices]); fr.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
for y0 in (0.10, 0.0, -0.1, -0.2, -0.3, -0.4):
    s = np.abs(pts[:, 1] - y0) < 0.02
    if s.any(): print(f"quadro em y {y0:+.2f}: topo {pts[s, 2].max():.3f}")
for t in R.animation_data.nla_tracks: t.mute = False
