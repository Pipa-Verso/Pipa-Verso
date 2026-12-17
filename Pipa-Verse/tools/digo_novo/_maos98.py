import bpy, sys, importlib, math
from mathutils import Vector, Quaternion
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib); import ref_manivela; importlib.reload(ref_manivela)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; sc = bpy.context.scene
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = bpy.data.actions["digo_pipa_parado"]; sc.frame_set(1)
U = Vector((0, 0, 1)); F = Vector((0, -1, 0))
DIR = (Quaternion(U, math.radians(-15)) @ (F * math.cos(math.radians(32)) + U * math.sin(math.radians(32)))).normalized()
hip = R.matrix_world @ R.data.bones["Hips"].head_local
C = Vector((hip.x, hip.y, 0)) + F * 0.33 + U * ((R.matrix_world @ R.data.bones["LeftArm"].head_local).z - 0.24)
ref_manivela.colocar(C)
md = R.matrix_world @ ((R.pose.bones["RightHandIndex1"].head + R.pose.bones["RightHandPinky1"].head) * 0.5)
ref_manivela.linha(C, md, DIR)
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name, "carretel_manivela", "linha_ref_digo"))
P = globals().get("PREF", "98")
for v, yaw, pit in (("e_frente", 20, 15), ("e_lado", 80, 10), ("e_baixo", 30, -40)):
    foto_lib.render(f"{P}_{v}", (C.x + 0.06, C.y, C.z), 0.30, yaw, pit, res=(600, 600))
for v, yaw, pit in (("d_frente", -10, 5), ("d_lado", -90, 5), ("d_tras", 160, 10)):
    foto_lib.render(f"{P}_{v}", tuple(md), 0.30, yaw, pit, res=(600, 600))
foto_lib.render(f"{P}_corpo", (0, -0.15, 1.0), 2.0, -40, 8, res=(600, 600))
for t in R.animation_data.nla_tracks: t.mute = False
