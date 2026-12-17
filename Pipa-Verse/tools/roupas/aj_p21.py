import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import ali_pesos as AP, foto, poses as P; importlib.reload(AP); importlib.reload(foto)
foto.hdri()
AP.fotos_pose('A4_Regata_Preta', ('torcer',), tipo='cima')
AP.fotos_pose('A4_Luvas_Pretas', ('bracos_cima',), tipo='cima')
AP.fotos_pose('A5_Polainas', ('passo',), tipo='baixo')
o = bpy.data.objects['A5_Polainas']; esq = bpy.data.objects['Esq_F']
P.aplicar(esq, 'passo'); v1, _, _ = P.malha(o); P.zerar(esq); v0, _, _ = P.malha(o)
import numpy as np
d = np.array([(a - b).length for a, b in zip(v0, v1)]); print('polainas: deslocamento no passo mm', round(d.max() * 1000, 1), round(np.median(d) * 1000, 1))
