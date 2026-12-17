import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar, ali_pesos as AP, foto, poses as P
for m in (pesos, poses, preparar, AP, foto): importlib.reload(m)
n = 'A1_Calca'; o = bpy.data.objects[n]
for m in list(o.modifiers): o.modifiers.remove(m)
o.parent = None; o.matrix_world.identity()
AP.restaurar_malha(n)
print('RASGO', AP.separar_pernas_costuradas(o)); AP.afastar_pernas(o)
AP.rodar([n])
foto.hdri(); esq = bpy.data.objects['Esq_F']
col = o.users_collection[0]
for x in col.objects: x.hide_viewport = (x.name != n)
P.aplicar(esq, 'passo')
foto.ver('aj_P_A1_Calca_passo_lado', ['Corpo_F', col.name], 'lado2', perto=((0.0, 0.0, 0.5), 1.2))
foto.ver('aj_P_A1_Calca_passo_34', ['Corpo_F', col.name], '34', perto=((0.0, -0.02, 0.5), 1.3))
P.zerar(esq)
foto.ver('aj_P_A1_Calca_repouso_frente', ['Corpo_F', col.name], 'frente', perto=((0.0, 0.0, 0.5), 1.2))
for x in col.objects: x.hide_viewport = False
