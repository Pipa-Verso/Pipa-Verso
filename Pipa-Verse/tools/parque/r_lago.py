import sys, importlib, bpy
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\parque")
import gerar_parque as G, lago_agua as L, texturizar_parque as T, foto_eevee as F
for m in (G, L, T, F): importlib.reload(m)
G.PL = None
L.construir()
T.rodar()
print(F.foto("lago_1", (100, -112, 14), (100, -76, -0.5), lente=28))
print(F.foto("lago_2", (88, -92, 2.2), (104, -76, -0.2), lente=24))
