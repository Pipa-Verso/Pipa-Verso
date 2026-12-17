import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar, ali_pesos as AP, foto
for m in (pesos, poses, preparar, AP, foto): importlib.reload(m)
for n in ('A1_Calca', 'A11_Calca'):
    o = bpy.data.objects[n]
    for m in list(o.modifiers): o.modifiers.remove(m)
    o.parent = None; o.matrix_world.identity()
    AP.restaurar_malha(n)
    print('RASGO', n, AP.separar_pernas_costuradas(o))
AP.rodar(['A1_Calca', 'A11_Calca'])
foto.hdri()
AP.fotos_pose('A1_Calca', ('passo', 'agachar'), tipo='baixo')
AP.fotos_pose('A11_Calca', ('passo',), tipo='baixo')
