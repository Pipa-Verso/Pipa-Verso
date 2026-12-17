import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar, ali_pesos as AP
for m in (pesos, poses, preparar, AP): importlib.reload(m)
AP.lote2("A12_Ciclista_preto,A13_Legging_preto,A13_Saia_preto".split(','))
bpy.ops.wm.save_mainfile(); print('SALVO')
