import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar, ali_pesos as AP, foto
for m in (pesos, poses, preparar, AP, foto): importlib.reload(m)
print('REF calca', preparar.medir('Ref_calca_social_F_0_roupa', 'F', ('passo', 'agachar')))
foto.hdri()
print(AP.fotos_pose('A9_Calca_azul', ('passo', 'agachar')))
