import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
P = 'anr'
rig = bpy.data.objects['Digo_novo_rig']; rig.data.pose_position = 'POSE'; rig.hide_set(True)
bpy.data.objects['Digo_novo_malha'].hide_set(True)
for o in bpy.data.collections['Digo_avatar'].objects: o.hide_set(o.name in ('D_cilios',))
cena = bpy.context.scene
ACOES = [('digo_andar_APROVADA', [1, 9, 17, 25]), ('digo_correr_APROVADA', [1, 6, 11, 16]), ('digo_acenar_APROVADA', [30]),
         ('digo_frustrado_APROVADA', [60]), ('digo_pipa_parado_APROVADA', [20]), ('digo_pedalar_sentado_bmx_APROVADA', [10, 40]),
         ('digo_comemorar_APROVADA', [40]), ('digo_falar_APROVADA', [60]), ('digo_montar_bmx_APROVADA', [30]), ('digo_tropecar_APROVADA', [30])]
for ac, quadros in ACOES:
    rig.animation_data.action = bpy.data.actions[ac]
    for q in quadros:
        cena.frame_set(q)
        h = rig.pose.bones['Hips']; c = rig.matrix_world @ h.head
        fl.render(f'{P}_{ac[5:13]}_{q}', (c.x, c.y, 0.8), 2.2, 30, 5, res=(700, 900))
