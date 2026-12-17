ACAO="digo_frustrado"
PREF="50"
QS=(31,51)
import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
R.animation_data.action = bpy.data.actions[globals().get("ACAO", "digo_frustrado")]
PREF = globals().get("PREF", "43")
for q in globals().get("QS", (24, 36)):
    bpy.context.scene.frame_set(q); h = R.matrix_world @ R.pose.bones["Head"].head
    for v, yaw, pit in (("frente", 0, 5), ("lado", 90, 5), ("tras", 180, 20), ("cima", 30, 55)):
        foto_lib.render(f"{PREF}_q{q:03d}_cab_{v}", (h.x, h.y, h.z + 0.1), 0.85, yaw, pit, res=(700, 700))
