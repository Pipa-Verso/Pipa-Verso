# t17 rodada7 (13/11/2026) — reexporta o andar APROVADO (andar_2m6) com a POSE DE REPOUSO como pose padrão dos ossos no FBX.
# Causa do pé escorregando no Play (rodada 6: 47 cm / 11 cm): o exportador FBX do Blender grava a transformação "Lcl" de cada osso
# com a pose do QUADRO ATUAL (export_fbx_bin.py: fbx_object_tx(rest=False)); o exportar_andar.py rodou no quadro 0 (perna esq. à
# frente 45°, dir. 6°, joelhos 15°/54°, quadril girado −12°). O Unity monta o avatar Humanoid do FBX (CreateFromThisModel) a partir
# dessa pose padrão → os músculos do clipe ficam medidos contra uma "T-pose" no meio do passo (esq. ≠ dir.) e, no avatar do jogador,
# cada perna sai deslocada (a esquerda pisa ~0,2 m antes, ainda indo para a frente). O andar antigo (andar_natural) tem o mesmo defeito.
# Correção: cópia da ação com UMA chave de repouso no quadro −10 (fora do ciclo), cena no quadro −10 na hora de exportar (pose padrão
# = repouso), cozimento só de 0 a N. A animação do ciclo é a MESMA (nada muda no que o Eduardo aprovou).
import bpy, os
sc = bpy.context.scene; arm = bpy.data.objects["Genies"]
ACAO = "andar_2m6"; a = bpy.data.actions[ACAO]
fs = int(a["q0"]); N = int(a["n"]); QR = fs - 10
D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada7_andar/export/"; os.makedirs(D, exist_ok=True)
saida = D + "genies_andar_jogador.fbx"
e = a.copy(); e.name = ACAO + "_export_tmp"
def curvas(act):
    out = []
    for ly in act.layers:
        for st in ly.strips:
            for cb in st.channelbags: out += list(cb.fcurves)
    return out
ossos = set()
for fc in curvas(e):
    for m in list(fc.modifiers): fc.modifiers.remove(m)          # sem o laço (CYCLES) da prévia
    if fc.data_path.startswith('pose.bones["'): ossos.add(fc.data_path.split('"')[1])
acao0 = arm.animation_data.action; slot0 = arm.animation_data.action_slot
arm.animation_data.action = e
if arm.animation_data.action_slot is None and len(e.slots): arm.animation_data.action_slot = e.slots[0]
for b in ossos:
    pb = arm.pose.bones[b]; pb.matrix_basis.identity()
    pb.keyframe_insert("location", frame=QR); pb.keyframe_insert("rotation_quaternion", frame=QR)
for fc in curvas(e):
    for k in fc.keyframe_points: k.interpolation = 'LINEAR'
pai = arm.parent; mpi = arm.matrix_parent_inverse.copy(); mw = arm.matrix_world.copy()
arm.parent = None; arm.matrix_world.identity()
sel = [o for o in sc.objects if o.select_get()]; ativo = bpy.context.view_layer.objects.active; fr0 = (sc.frame_start, sc.frame_end); f0 = sc.frame_current
for o in sc.objects: o.select_set(False)
arm.select_set(True); bpy.context.view_layer.objects.active = arm
sc.frame_set(QR)                                   # pose padrão gravada no FBX = repouso
sc.frame_start = fs; sc.frame_end = fs + N
bpy.ops.export_scene.fbx(filepath=saida, use_selection=True, object_types={'ARMATURE'}, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', primary_bone_axis='Y', secondary_bone_axis='X')
arm.parent = pai; arm.matrix_parent_inverse = mpi; arm.matrix_world = mw
sc.frame_start, sc.frame_end = fr0
arm.animation_data.action = acao0
if slot0 is not None: arm.animation_data.action_slot = slot0
bpy.data.actions.remove(e)
for o in sc.objects: o.select_set(o in sel)
bpy.context.view_layer.objects.active = ativo; sc.frame_set(f0)
result = {"fbx": saida, "quadros": [fs, fs + N], "fps": sc.render.fps, "pose_padrao": "repouso (quadro %d)" % QR}
print(result)
