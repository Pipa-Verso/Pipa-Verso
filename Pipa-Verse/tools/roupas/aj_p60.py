import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, preparar, ali_pesos as AP
for m in (pesos, P, preparar, AP): importlib.reload(m)

AP.rodar(['A1_Jaqueta'], ('bracos_cima', 'bracos_frente', 'torcer'))
