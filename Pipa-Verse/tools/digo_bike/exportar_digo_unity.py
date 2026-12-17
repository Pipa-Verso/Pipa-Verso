# Exporta para o Unity o Digo com o esqueleto do jogador: FBX (Digo_genies + Digo_corpo, repouso, na origem) e as poses
# calculadas do Digo (pedalar sentado, parado, montar) no mesmo formato das do jogador (exportar_pose_json.py), com dedos.
import bpy, sys, os
from mathutils import Matrix
UN = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
N = bpy.data.objects["Digo_genies"]; C = bpy.data.objects["Digo_corpo"]
src = open(r"D:/Pipa Verse/Pipa-Verse/Animacoes/CMU/exportar_pose_json.py", encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
a = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
src = src.replace(a, a + ' + ' + repr(DEDOS))
src = src.replace('arm = bpy.data.objects["Genies"]; arm.animation_data.action = bpy.data.actions[ACAO]',
                  'arm = bpy.data.objects["Digo_genies"]; arm.animation_data.action = bpy.data.actions[ACAO]\n'
                  'if arm.animation_data.action_slot is None and len(arm.animation_data.action.slots): arm.animation_data.action_slot = arm.animation_data.action.slots[0]')
acao_antes = N.animation_data.action if N.animation_data else None
for arq, acao in (("pose_digo_pedalar_sentado_bmx", "digo_pedalar_sentado_bmx"), ("pose_digo_parado_bmx", "digo_parado_bmx"), ("pose_digo_montar_bmx", "digo_montar_bmx")):
    sys.argv = ["blender", "--", UN + "Resources/" + arq + ".json", acao]
    exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
# FBX: repouso, na origem
N.animation_data.action = None
for pb in N.pose.bones: pb.matrix_basis = Matrix.Identity(4)
mw = N.matrix_world.copy(); N.matrix_world = Matrix.Identity(4)
bpy.context.view_layer.update()
pasta = UN + "Resources/DigoGenies/"; os.makedirs(pasta, exist_ok=True)
for o in bpy.context.selected_objects: o.select_set(False)
C.hide_set(False); N.hide_set(False); N.select_set(True); C.select_set(True); bpy.context.view_layer.objects.active = N
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
with bpy.context.temp_override(window=win, area=area, active_object=N, selected_objects=[N, C]):
    bpy.ops.export_scene.fbx(filepath=pasta + "digo_genies.fbx", use_selection=True, object_types={'ARMATURE', 'MESH'},
                             axis_forward='-Z', axis_up='Y', bake_space_transform=False, apply_scale_options='FBX_SCALE_ALL',
                             add_leaf_bones=False, use_armature_deform_only=False, bake_anim=False, path_mode='AUTO', mesh_smooth_type='FACE')
N.matrix_world = mw
if acao_antes: N.animation_data.action = acao_antes
bpy.context.view_layer.update()
print("FBX", pasta + "digo_genies.fbx", os.path.getsize(pasta + "digo_genies.fbx"))
