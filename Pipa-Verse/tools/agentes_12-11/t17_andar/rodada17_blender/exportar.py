# t17 rodada17 — exporta as ações *_CHAO1611 do esqueleto Genies para export/genies_<nome>.fbx com as MESMAS opções dos FBX
# originais (tools/animacao/natacao/fbx_natacao.py: só armature, sem leaf bones, bake 30/s, -Z frente / Y cima, FBX_SCALE_ALL),
# e confere: reimporta cada FBX e compara TODOS os ossos em TODOS os quadros com a ação (e o nº de ossos/quadros com o original).
import bpy, os
sc = bpy.context.scene; sc.render.fps = 30; sc.render.fps_base = 1.0
D = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada17_blender/export/"
os.makedirs(D, exist_ok=True)
FBX = {'cadeira_sentar': 'genies_cadeira_sentar.fbx', 'cadeira_sentado': 'genies_cadeira_sentado.fbx', 'cadeira_levantar': 'genies_cadeira_levantar.fbx',
       'pegar_chao': 'genies_pegar_chao_genies.fbx', 'reacao_cambalear': 'genies_reacao_cambalear.fbx', 'reacao_cair': 'genies_reacao_cair.fbx',
       'reacao_levantar': 'genies_reacao_levantar.fbx'}
NOMES = EXPORTAR if 'EXPORTAR' in globals() else list(FBX)
arm = bpy.data.objects['Genies']
mw = arm.matrix_world.copy(); arm.matrix_world.identity()
sel = [o for o in sc.objects if o.select_get()]; ativo = bpy.context.view_layer.objects.active; ac0 = arm.animation_data.action
fs0 = (sc.frame_start, sc.frame_end)
res = {}
for nome in NOMES:
    for o in sc.objects: o.select_set(False)
    arm.hide_set(False); arm.select_set(True); bpy.context.view_layer.objects.active = arm
    a = bpy.data.actions[nome + '_CHAO1611']
    arm.animation_data.action = a; f0, f1 = map(int, a.frame_range); sc.frame_start = f0; sc.frame_end = f1
    caminho = D + FBX[nome]
    bpy.ops.export_scene.fbx(filepath=caminho, use_selection=True, object_types={'ARMATURE'}, add_leaf_bones=False,
        bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=0.0, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', primary_bone_axis='Y', secondary_bone_axis='X')
    # confere reimportando
    antes = set(bpy.data.objects); acts0 = set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=caminho, use_anim=True, ignore_leaf_bones=False, automatic_bone_orientation=False)
    sc.render.fps = 30
    novos = [o for o in bpy.data.objects if o not in antes]; na = [x for x in bpy.data.actions if x not in acts0]
    imp = [o for o in novos if o.type == 'ARMATURE'][0]
    i0, i1 = map(int, imp.animation_data.action.frame_range)
    pior = 0.0
    for f in range(f0, f1 + 1):
        sc.frame_set(f + 1); bpy.context.view_layer.update(); Mi = {pb.name: (imp.matrix_world @ pb.matrix).copy() for pb in imp.pose.bones}
        sc.frame_set(f); bpy.context.view_layer.update()
        for pb in arm.pose.bones:
            M = arm.matrix_world @ pb.matrix
            pior = max(pior, (M.translation - Mi[pb.name].translation).length)
    orig = bpy.data.objects.get('FBX_' + nome)
    res[nome] = dict(arquivo=caminho, kb=round(os.path.getsize(caminho) / 1024), quadros_import=(i0, i1), ossos=len(imp.data.bones),
                     ossos_original=len(orig.data.bones) if orig else None,
                     quadros_original=tuple(map(int, orig.animation_data.action.frame_range)) if orig else None,
                     dif_reimport_mm=round(pior * 1000, 3))
    for o in novos: bpy.data.objects.remove(o, do_unlink=True)
    for x in na: bpy.data.actions.remove(x)
arm.matrix_world = mw; arm.animation_data.action = ac0; sc.frame_start, sc.frame_end = fs0
for o in sc.objects: o.select_set(o in sel)
result = res
