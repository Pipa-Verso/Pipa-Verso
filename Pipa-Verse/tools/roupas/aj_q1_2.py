import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar, ali_pesos as AP
for m in (pesos, poses, preparar, AP): importlib.reload(m)
AP.lote2("A2_Munhequeira_roxo,A2_Meiao,A3_Top_rosa,A3_Luva_rosa".split(','))
bpy.ops.wm.save_mainfile(); print('SALVO')
