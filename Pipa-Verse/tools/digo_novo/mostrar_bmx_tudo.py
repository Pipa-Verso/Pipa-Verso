# Prévia das 3 da BMX do Digo na ordem do jogo (DigoNaBike): pedala 2 voltas → parado → desce (montar ao contrário).
# As peças da BMX seguem: pedivela/rodas no pedalar; no parado e no descer o pedivela fica parado e a bike inclina.
import bpy, sys, importlib, math
from mathutils import Vector, Euler
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import bmx_pecas as BP; importlib.reload(BP)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; sc = bpy.context.scene
def ss(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)
def alfa(f):
    ks = [(0, 12.0), (12, 46.0), (30, 46.0), (40, 0.0)]
    if f <= 0: return ks[0][1]
    for (fa, a), (fb, b) in zip(ks, ks[1:]):
        if f <= fb: return a + (b - a) * ss((f - fa) / (fb - fa))
    return ks[-1][1]
R.animation_data.action = None
for t in list(R.animation_data.nla_tracks): R.animation_data.nla_tracks.remove(t)
tr = R.animation_data.nla_tracks.new(); tr.name = "previa_bmx"
s1 = tr.strips.new("pedalar", 1, bpy.data.actions["digo_pedalar_sentado_bmx"]); s1.action_frame_start = 1; s1.action_frame_end = 145; s1.repeat = 1.0          # 4 voltas de 36 q (145 = 1), olhares
s2 = tr.strips.new("parado", int(s1.frame_end) + 1, bpy.data.actions["digo_parado_bmx"]); s2.action_frame_end = 60
s3 = tr.strips.new("descer", int(s2.frame_end) + 1, bpy.data.actions["digo_montar_bmx"]); s3.use_reverse = True
A, Bf, C = int(s1.frame_end), int(s2.frame_end), int(s3.frame_end)
sc.frame_start, sc.frame_end = 1, C
for h in list(bpy.app.handlers.frame_change_post):
    if getattr(h, "__name__", "") in ("_ref_carretel_h", "_ref_linha_h", "_bmx_h", "_bmx_tudo_h"): bpy.app.handlers.frame_change_post.remove(h)
def _bmx_tudo_h(scene, *a):
    f = scene.frame_current
    try:
        if f <= A: BP.colocar(2 * math.pi * (f - 1) / 36, 0.0)
        elif f <= Bf: BP.colocar(math.pi / 2, 0.0)                              # parado: pedais nivelados, bike em pé
        else: BP.colocar(math.pi / 2, alfa(45 - (f - Bf - 1)))
    except Exception as e: print("bmx", e)
_bmx_tudo_h.__name__ = "_bmx_tudo_h"
bpy.app.handlers.frame_change_post.append(_bmx_tudo_h)
vis = {R.name, M.name, "BMX_Azul"} | {o.name for o in BP.BR.children}
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in vis)
sc.frame_set(1)
for w in bpy.context.window_manager.windows:
    for ar in w.screen.areas:
        if ar.type == 'VIEW_3D':
            sp = ar.spaces[0]; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
            r3 = sp.region_3d; r3.view_location = Vector((0.15, -0.15, 0.55)); r3.view_distance = 2.6; r3.view_perspective = 'PERSP'
            r3.view_rotation = Euler((math.radians(80), 0, math.radians(-35)), 'XYZ').to_quaternion()
bpy.ops.wm.save_mainfile(); print("salvo", C, "quadros")
