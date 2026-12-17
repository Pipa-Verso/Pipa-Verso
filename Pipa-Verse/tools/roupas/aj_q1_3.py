import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar, ali_pesos as AP
for m in (pesos, poses, preparar, AP): importlib.reload(m)
AP.lote2("A3_Saia_rosa,A3_Short_forro_rosa,A3_Polaina_rosa".split(','))
bpy.ops.wm.save_mainfile(); print('SALVO')
