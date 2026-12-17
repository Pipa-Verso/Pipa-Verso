import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
rig = bpy.data.objects['Digo_novo_rig']; cena = bpy.context.scene; rig.data.pose_position = 'POSE'
def ir(ac, q):
    rig.animation_data.action = bpy.data.actions[ac]; cena.frame_set(q)
def pos(osso):
    return tuple(rig.matrix_world @ rig.pose.bones[osso].head)
ir('digo_pedalar_sentado_bmx_APROVADA', 10)
c = pos('Head'); fl.render('pt3_cabeca_ped', (c[0], c[1], c[2]+0.12), .5, 120, 10, res=(800, 800))
ir('digo_correr_APROVADA', 6)
c = pos('LeftLeg'); fl.render('pt3_joelho_cor', c, .45, 40, 10, res=(800, 800))
c = pos('RightLeg'); fl.render('pt3_joelho_cor2', c, .45, -40, 10, res=(800, 800))
ir('digo_frustrado_APROVADA', 60)
c = pos('Head'); fl.render('pt3_cabeca_fru', (c[0], c[1], c[2]+0.12), .5, 20, 25, res=(800, 800))
