import sys, importlib, bpy, time
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\parque")
import gerar_parque as G, lago_agua as L, agua_fisica_blender as A
for m in (G, L, A): importlib.reload(m)
G.PL = None
oa, rel = A.construir()
t = time.time(); print("bake", A.assar(oa), round(time.time() - t, 1), "s")
print("\n".join(A.medir(oa)))
