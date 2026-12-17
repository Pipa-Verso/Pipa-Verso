import sys, importlib, bpy
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\parque")
import gerar_parque as G
importlib.reload(G)
for e in ["perimetro"]:
    G.etapa(e)
G.enquadrar_topo()
print(len(bpy.data.objects), "objetos")
