import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies"); sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import roupas_digo as R, pesos, preparar as PR, foto
for m in (R, pesos, PR, foto): importlib.reload(m)
R.bermuda_base(); R.tudo(('Bermuda_Digo',))
a, d = PR.preparar('Bermuda_Digo', 'Ref_calca_social_F_0_roupa', 'baixo', pesos.colecao('Digo_roupas_M'))
print('PREP', a, d, PR.medir('Bermuda_Digo', 'F', ('bracos_cima', 'passo', 'agachar')))
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
foto.ver('d2_bermuda', ['Corpo_F', 'Digo_roupas'], 'frente', perto=((0.0, -0.02, 0.55), 0.9))
bpy.ops.wm.save_mainfile()
