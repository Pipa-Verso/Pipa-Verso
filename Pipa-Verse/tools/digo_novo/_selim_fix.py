import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import bmx_pecas as BP; importlib.reload(BP)
print("selim desce (espaço da bike):", tuple(round(x, 3) for x in BP.selim_desce(0.097 / BP.ESC)))
BP.colocar(0.0, 0.0)
