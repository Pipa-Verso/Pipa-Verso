# Mostra uma ação de BMX do Digo em loop com as peças da bike seguindo (pedivela, pedais, rodas; selim baixo do Digo).
import bpy, sys, importlib, math
from mathutils import Vector, Euler
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import bmx_pecas as BP; importlib.reload(BP)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; sc = bpy.context.scene
ACAO = globals().get("ACAO", "digo_pedalar_sentado_bmx"); TH = globals().get("TH", "ciclo")
for t in list(R.animation_data.nla_tracks): R.animation_data.nla_tracks.remove(t)
R.animation_data.action = bpy.data.actions[ACAO]
f0, f1 = map(int, R.animation_data.action.frame_range); sc.frame_start, sc.frame_end = f0, f1 - (1 if TH == "ciclo" else 0)
for h in list(bpy.app.handlers.frame_change_post):
    if getattr(h, "__name__", "") in ("_ref_carretel_h", "_ref_linha_h", "_bmx_h"): bpy.app.handlers.frame_change_post.remove(h)
def _bmx_h(scene, *a):
    try:
        th = 2 * math.pi * (scene.frame_current - 1) / 36 if TH == "ciclo" else 0.0
        BP.colocar(th)
    except Exception as e: print("bmx", e)
bpy.app.handlers.frame_change_post.append(_bmx_h)
vis = {R.name, M.name, "BMX_Azul"} | {o.name for o in BP.BR.children}
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in vis)
sc.frame_set(f0)
for w in bpy.context.window_manager.windows:
    for ar in w.screen.areas:
        if ar.type == 'VIEW_3D':
            sp = ar.spaces[0]; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
            r3 = sp.region_3d; r3.view_location = Vector((0, -0.18, 0.62)); r3.view_distance = 2.2; r3.view_perspective = 'PERSP'
            r3.view_rotation = Euler((math.radians(82), 0, math.radians(-60)), 'XYZ').to_quaternion()
bpy.ops.wm.save_mainfile(); print("salvo", ACAO)
