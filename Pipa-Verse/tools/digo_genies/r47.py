import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V; importlib.reload(V)
V.deformar(V.trazer()); V.folga_pescoco(bpy.data.objects['Camiseta_Digo_M'])
print(V.simular_camiseta(bpy.data.objects['Camiseta_Digo_M']))
