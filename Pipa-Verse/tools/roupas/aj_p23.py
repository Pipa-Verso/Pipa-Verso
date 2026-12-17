import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar, ali_pesos as AP, foto
for m in (pesos, poses, preparar, AP, foto): importlib.reload(m)
AP.rodar(['A1_Calca'])
foto.hdri()
AP.fotos_pose('A1_Calca', ('passo',), tipo='baixo')

