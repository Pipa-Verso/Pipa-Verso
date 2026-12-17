ACAO="digo_puxar_linha"
PREF="88"
QS=(1,4,7,13)
import bpy, sys, importlib, math
from mathutils import Vector, Quaternion
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib); import ref_manivela; importlib.reload(ref_manivela)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; sc = bpy.context.scene
R.animation_data.action = bpy.data.actions[globals().get("ACAO", "digo_pipa_parado")]
U = Vector((0, 0, 1)); F = Vector((0, -1, 0))
DIR = (Quaternion(U, math.radians(-15)) @ (F * math.cos(math.radians(32)) + U * math.sin(math.radians(32)))).normalized()
hip = R.matrix_world @ R.data.bones["Hips"].head_local
C = Vector((hip.x, hip.y, 0)) + F * 0.31 + U * ((R.matrix_world @ R.data.bones["LeftArm"].head_local).z - 0.24)
ref_manivela.colocar(C)
P = globals().get("PREF", "88")
for q in globals().get("QS", (1, 6)):
    sc.frame_set(q); mao = R.matrix_world @ R.pose.bones["RightHand"].tail
    ref_manivela.linha(C, mao, DIR)
    for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name, "carretel_manivela", "linha_ref_digo"))
    for v, yaw, pit in (("frente", 0, 8), ("diag", -40, 8), ("lado", -90, 5), ("perto", 30, 25)):
        perto = v == "perto"
        foto_lib.render(f"{P}_q{q:03d}_{v}", (C.x, C.y, C.z + 0.05) if perto else (0, -0.15, 1.0), 0.7 if perto else 2.0, yaw, pit, res=(500, 600))
