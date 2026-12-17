import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto, poses as P; importlib.reload(foto)
foto.hdri(); esq = bpy.data.objects['Esq_F']; P.zerar(esq)
col = bpy.data.objects['A1_Calca'].users_collection[0]
for x in col.objects: x.hide_viewport = (x.name != 'A1_Calca')
foto.ver('aj_P_A1_Calca_repouso_34', ['Corpo_F', col.name], '34', perto=((0.0, 0.0, 0.5), 1.3))
foto.ver('aj_P_A1_Calca_repouso_baixo', ['Corpo_F', col.name], 'sola', perto=((0.0, 0.0, 0.55), 0.6))
P.aplicar(esq, 'passo')
foto.ver('aj_P_A1_Calca_passo_lado', ['Corpo_F', col.name], 'lado2', perto=((0.0, 0.0, 0.5), 1.2))
P.zerar(esq)
for x in col.objects: x.hide_viewport = False
