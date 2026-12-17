# t17 rodada6 (13/11/2026) — FBX da ação andar_2m6 (rig Genies, só a armadura), do MESMO jeito das aprovadas
# (tools/perseguicao/unity_anim/exportar_morador.py = animacao/natacao/fbx_natacao.py). SÓ RODAR DEPOIS DO "APROVADO" DO EDUARDO.
# Rodar no Blender do arquivo Animacoes/Blender/genies_andar_2m6_APROVAR_2026-11-13.blend (MCP):
#   exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t17_andar\rodada6_andar\exportar_andar.py", encoding="utf-8").read())
# Nada é salvo no .blend. A armadura é tirada do "Esteira" (pai que anda 2,6 m/s só para a prévia) e posta na origem durante a
# exportação: o clipe sai NO LUGAR (o jogo é quem desloca o jogador), e volta tudo como estava.
import bpy
sc = bpy.context.scene; arm = bpy.data.objects["Genies"]
ACAO = "andar_2m6"
a = bpy.data.actions[ACAO]
assert arm.animation_data.action == a, arm.animation_data.action
D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada6_andar/export/"
import os; os.makedirs(D, exist_ok=True)
fs = int(a["q0"]); N = int(a["n"])          # gravados pelo gerador: primeiro quadro e quadros por passada (quadro fs+N = fs)
saida = D + "genies_andar_jogador.fbx"
pai = arm.parent; mpi = arm.matrix_parent_inverse.copy(); mw = arm.matrix_world.copy()
arm.parent = None; arm.matrix_world.identity()
sel = [o for o in sc.objects if o.select_get()]; ativo = bpy.context.view_layer.objects.active; fr0 = (sc.frame_start, sc.frame_end); f0 = sc.frame_current
for o in sc.objects: o.select_set(False)
arm.select_set(True); bpy.context.view_layer.objects.active = arm
sc.frame_start = fs; sc.frame_end = fs + N
bpy.ops.export_scene.fbx(filepath=saida, use_selection=True, object_types={'ARMATURE'}, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', primary_bone_axis='Y', secondary_bone_axis='X')
arm.parent = pai; arm.matrix_parent_inverse = mpi; arm.matrix_world = mw
sc.frame_start, sc.frame_end = fr0
for o in sc.objects: o.select_set(o in sel)
bpy.context.view_layer.objects.active = ativo; sc.frame_set(f0)
result = {"fbx": saida, "quadros": [fs, fs + N], "fps": sc.render.fps, "dur_s": N / sc.render.fps}
print(result)
