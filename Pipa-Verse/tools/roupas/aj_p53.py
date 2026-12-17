import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, preparar, ali_pesos as AP, foto
for m in (pesos, P, preparar, AP, foto): importlib.reload(m)
AP.rodar(['A14_Short_azul', 'A14_Short_preto', 'A15_Short_lacos', 'A9_Calca_azul'])
foto.hdri()
AP.fotos_pose('A14_Short_azul', ('passo',), tipo='baixo'); AP.fotos_pose('A14_Short_preto', ('passo',), tipo='baixo')
