import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, preparar, ali_pesos as AP, foto
for m in (pesos, P, preparar, AP, foto): importlib.reload(m)
AP.rodar(['A1_Calca', 'A6_Calca', 'A15_Short_flores'])
foto.hdri()
AP.fotos_pose('A1_Calca', ('passo',), tipo='baixo')
