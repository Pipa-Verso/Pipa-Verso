# Prévia: pipa_parado (2 laços de 60 q) e depois 4 puxadas (puxar_linha, 24 q), com o carretel de manivela do jogador
# e a linha tambor→mão→pipa seguindo a mão a cada quadro (só referência; nada disso vai ao Unity).
import bpy, sys, importlib, math
from mathutils import Vector, Euler, Quaternion
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import ref_manivela; importlib.reload(ref_manivela)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]; sc = bpy.context.scene
R.animation_data.action = None
for t in list(R.animation_data.nla_tracks): R.animation_data.nla_tracks.remove(t)
tr = R.animation_data.nla_tracks.new(); tr.name = "previa_pipa"
s1 = tr.strips.new("pipa_parado", 1, bpy.data.actions["digo_pipa_parado"]); s1.repeat = 2.0
s2 = tr.strips.new("puxar_linha", int(s1.frame_end) + 1, bpy.data.actions["digo_puxar_linha"]); s2.repeat = 4.0
sc.frame_start, sc.frame_end = 1, int(s2.frame_end)
U = Vector((0, 0, 1)); F = Vector((0, -1, 0))
DIR = (Quaternion(U, math.radians(-15)) @ (F * math.cos(math.radians(32)) + U * math.sin(math.radians(32)))).normalized()
hip = R.matrix_world @ R.data.bones["Hips"].head_local
C = Vector((hip.x, hip.y, 0)) + F * 0.33 + U * ((R.matrix_world @ R.data.bones["LeftArm"].head_local).z - 0.24)
ref_manivela.colocar(C)
for h in list(bpy.app.handlers.frame_change_post):
    if getattr(h, "__name__", "") in ("_ref_carretel_h", "_ref_linha_h"): bpy.app.handlers.frame_change_post.remove(h)
def _ref_linha_h(scene, *a):
    try: ref_manivela.linha(C, R.matrix_world @ ((R.pose.bones["RightHandIndex1"].head + R.pose.bones["RightHandPinky1"].head) * 0.5), DIR)
    except Exception as e: print("linha", e)
bpy.app.handlers.frame_change_post.append(_ref_linha_h)
sc.frame_set(1)
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name, "carretel_manivela", "linha_ref_digo"))
for w in bpy.context.window_manager.windows:
    for ar in w.screen.areas:
        if ar.type == 'VIEW_3D':
            sp = ar.spaces[0]; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
            r3 = sp.region_3d; r3.view_location = Vector((0, -0.3, 1.05)); r3.view_distance = 3.2; r3.view_perspective = 'PERSP'
            r3.view_rotation = Euler((math.radians(82), 0, math.radians(-55)), 'XYZ').to_quaternion()
bpy.ops.wm.save_mainfile(); print("salvo", sc.frame_end, "quadros")
