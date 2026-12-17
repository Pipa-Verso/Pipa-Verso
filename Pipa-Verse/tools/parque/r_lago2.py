import sys, importlib, bpy
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\parque")
import gerar_parque as G, lago_agua as L, foto_eevee as F
for m in (G, L, F): importlib.reload(m)
L.mat_agua_blender()
bpy.context.scene.frame_set(1)
print(F.foto("lago_1", (100, -112, 14), (100, -76, -0.5), lente=28))
print(F.foto("lago_2", (88, -92, 2.2), (104, -76, -0.2), lente=24))
print(F.foto("lago_3", (84, -70, 6), (92, -78, -0.6), lente=24))
