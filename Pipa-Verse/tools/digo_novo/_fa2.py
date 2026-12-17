ACAO="digo_frustrado"
PREF="54"
QS=(1,13,17,21,25,45,63,67,71,75,85,95)
VISTAS=(("frente",-20),("lado",-75))
import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
ACAO = globals().get("ACAO", "digo_correr"); PREF = globals().get("PREF", "28"); QS = globals().get("QS", (1, 4, 7, 10, 13, 16, 19))
VISTAS = globals().get("VISTAS", (("frente", -25), ("lado", 90), ("costas", 160)))
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
R.animation_data.action = bpy.data.actions[ACAO]
for q in QS:
    bpy.context.scene.frame_set(q)
    for v, yaw in VISTAS:
        foto_lib.render(f"{PREF}_q{q:03d}_{v}", (0, 0, 0.8), 1.8, yaw, 5, res=(600, 900))
