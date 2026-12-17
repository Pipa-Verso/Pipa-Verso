ACAO="digo_parado_bmx"
PREF="124"
QS=(1,31)
TH_FOTO=-1.2
INCL_FOTO=26.0
import bpy, sys, importlib, math
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import foto_lib; importlib.reload(foto_lib); import bmx_pecas as BP; importlib.reload(BP)
from mathutils import Vector
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; sc = bpy.context.scene
for t in R.animation_data.nla_tracks: t.mute = True
if globals().get("SELIM_DZ"): print("selim desceu", tuple(round(x, 3) for x in BP.selim_desce(SELIM_DZ)))
R.animation_data.action = bpy.data.actions[globals().get("ACAO", "digo_pedalar_sentado_bmx")]
vis = {R.name, M.name, "BMX_Azul"} | {o.name for o in BP.BR.children}
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in vis)
P = globals().get("PREF", "120"); TH_FOTO = globals().get("TH_FOTO"); INCL_FOTO = globals().get("INCL_FOTO", 0.0)
for q in globals().get("QS", (1, 10, 19, 28)):
    sc.frame_set(q); BP.colocar(TH_FOTO if TH_FOTO is not None else 2 * math.pi * (q - 1) / 36, INCL_FOTO); bpy.context.view_layer.update()
    for v, yaw, pit, alvo, dist in (("lado", -90, 5, (0, -0.18, 0.62), 1.45), ("frente", -25, 8, (0, -0.18, 0.62), 1.45), ("tras", 150, 15, (0, -0.18, 0.62), 1.45)):
        foto_lib.render(f"{P}_q{q:03d}_{v}", alvo, dist, yaw, pit, res=(600, 600))
sc.frame_set(1); BP.colocar(TH_FOTO if TH_FOTO is not None else 0.0, INCL_FOTO); bpy.context.view_layer.update()
for L, yaw in (("Left", 60), ("Right", -60)):
    c = R.matrix_world @ R.pose.bones[f"{L}HandMiddle1"].head
    foto_lib.render(f"{P}_mao_{L}", tuple(c), 0.30, yaw, 20, res=(600, 600))
for t in R.animation_data.nla_tracks: t.mute = False
