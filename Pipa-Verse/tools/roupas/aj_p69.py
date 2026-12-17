import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, preparar, ali_pesos as AP, foto
for m in (pesos, P, preparar, AP, foto): importlib.reload(m)
AP.rodar(['A5_Cinto'], ('passo', 'agachar', 'torcer'))
foto.hdri()
o = bpy.data.objects['A5_Cinto']; col = o.users_collection[0]; esq = bpy.data.objects['Esq_F']
for x in col.objects: x.hide_viewport = (x != o)
P.aplicar(esq, 'agachar')
foto.ver('aj_P2_A5_Cinto_agachar_final_lado', ['Corpo_F', col.name], 'lado')
foto.ver('aj_P2_A5_Cinto_agachar_final_frente', ['Corpo_F', col.name], 'frente', perto=((0.0, -0.1, 0.62), 0.45))
P.zerar(esq)
for x in col.objects: x.hide_viewport = False
bpy.ops.wm.save_mainfile(); print('SALVO')
