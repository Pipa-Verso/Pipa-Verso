import sys, importlib, bpy
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\parque")
import gerar_parque as G
importlib.reload(G)
print(G.foto("topo", (0, 0, 600), (0, 0, 0), orto=420))
print(G.foto("aerea", (-40, -330, 260), (10, 0, 0), lente=30))
