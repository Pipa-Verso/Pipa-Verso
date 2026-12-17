import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
bpy.data.objects['Digo_novo_malha'].hide_set(True)
rig = bpy.data.objects['Digo_novo_rig']; rig.data.pose_position = 'POSE'
rig.hide_set(True)
velho = bpy.data.objects['Digo_novo_malha']
novos = [o for o in bpy.data.collections['Digo_avatar'].objects if o.name not in ('D_cilios','D_sobrancelha')]
cena = bpy.context.scene
ACOES = [('digo_andar_APROVADA', [1, 9, 17, 25]), ('digo_correr_APROVADA', [1, 6, 11]), ('digo_acenar_APROVADA', [30]),
         ('digo_frustrado_APROVADA', [60]), ('digo_pipa_parado_APROVADA', [20]), ('digo_pedalar_sentado_bmx_APROVADA', [10])]
for ac, quadros in ACOES:
    rig.animation_data.action = bpy.data.actions[ac]
    for q in quadros:
        cena.frame_set(q)
        for nome, mostrar in (('novo', True), ('velho', False)):
            velho.hide_set(mostrar)
            for o in novos: o.hide_set(not mostrar)
            fl.render(f'an_{ac[5:12]}_{q}_{nome}', (0, 0, .8), 2.4, 30, 5, res=(700, 900))
velho.hide_set(True)
for o in novos: o.hide_set(False)
