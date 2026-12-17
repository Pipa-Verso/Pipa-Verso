import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos; importlib.reload(pesos)
gm = bpy.data.collections['Gari_M']; pol = bpy.data.collections['Policial']
for n in ('Calca_gari', 'Camisa_gari'): print(n, 'sem peso', pesos.fazer(n, 'F', 'M', gm))
for n in ('Calca_policial', 'Camisa_policial'): print(n, 'sem peso', pesos.fazer(n, 'F', 'M', pol))
