import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
rig = bpy.data.objects['Digo_novo_rig']; cena = bpy.context.scene; rig.data.pose_position = 'POSE'
velho = bpy.data.objects['Digo_novo_malha']; novos = [o for o in bpy.data.collections['Digo_avatar'].objects if o.name != 'D_cilios']
rig.animation_data.action = bpy.data.actions['digo_correr_APROVADA']; cena.frame_set(6)
c = tuple(rig.matrix_world @ rig.pose.bones['RightLeg'].head)
velho.hide_set(False)
for o in novos: o.hide_set(True)
fl.render('cmp_velho_joelho', c, .45, -40, 10, res=(800, 800))
velho.hide_set(True)
for o in novos: o.hide_set(False)
