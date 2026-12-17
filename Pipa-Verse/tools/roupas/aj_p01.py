import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar, ali_pesos as AP
for m in (pesos, poses, preparar, AP): importlib.reload(m)
print(bpy.data.objects['Esq_F'].matrix_world == bpy.data.objects['Esq_F'].matrix_world.Identity(4), bpy.data.objects['Corpo_F_6_pele'].matrix_world.to_translation())
AP.rodar(['A9_Calca_azul'])
