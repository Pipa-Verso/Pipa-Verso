import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import foto_lib; importlib.reload(foto_lib); import bmx_pecas as BP; importlib.reload(BP)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; sc = bpy.context.scene
def ss(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)
def alfa(f):
    ks = [(0, 12.0), (12, 46.0), (30, 46.0), (40, 0.0)]
    if f <= 0: return ks[0][1]
    for (fa, a), (fb, b) in zip(ks, ks[1:]):
        if f <= fb: return a + (b - a) * ss((f - fa) / (fb - fa))
    return ks[-1][1]
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = bpy.data.actions["digo_montar_bmx"]
vis = {R.name, M.name, "BMX_Azul"} | {o.name for o in BP.BR.children}
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in vis)
P = globals().get("PREF", "160")
for q in globals().get("QS", (4, 8, 12, 16, 20, 24, 28, 32, 36, 44)):
    sc.frame_set(q + 1); BP.colocar(math.pi / 2, alfa(q)); bpy.context.view_layer.update()
    for v, yaw, pit in (("tras", 150, 15), ("lado", 90, 5), ("frente", -30, 8)):
        foto_lib.render(f"{P}_q{q:02d}_{v}", (0.35, 0.05, 0.45), 1.6, yaw, pit, res=(500, 500))
for t in R.animation_data.nla_tracks: t.mute = False
