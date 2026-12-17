import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
rig = bpy.data.objects['Digo_novo_rig']; cena = bpy.context.scene; rig.data.pose_position = 'POSE'
bpy.data.objects['Digo_novo_malha'].hide_set(True)
def ir(ac, q): rig.animation_data.action = bpy.data.actions[ac]; cena.frame_set(q)
def pos(o): return tuple(rig.matrix_world @ rig.pose.bones[o].head)
ir('digo_frustrado_APROVADA', 60); fl.render('p2_fru_axila', pos('RightArm'), .5, -60, 0, res=(800, 800)); fl.render('p2_fru_costas', pos('Spine2'), .8, 180, 10, res=(800, 800))
ir('digo_acenar_APROVADA', 30); fl.render('p2_acenar', pos('RightArm'), .6, -30, 5, res=(800, 800))
ir('digo_pipa_parado_APROVADA', 20); fl.render('p2_pipa', pos('Spine1'), .7, 20, 15, res=(800, 800))
ir('digo_comemorar_APROVADA', 40); fl.render('p2_comemorar', pos('Spine2'), 1.0, 25, 5, res=(800, 800))
ir('digo_pedalar_sentado_bmx_APROVADA', 40); fl.render('p2_pedalar', pos('Hips'), .8, 60, 10, res=(800, 800))
