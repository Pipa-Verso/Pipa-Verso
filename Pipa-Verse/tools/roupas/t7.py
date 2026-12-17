import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas as tx; importlib.reload(tx)
for n, c in [('Camisa_gari', tx.GARI_CAMISA), ('Calca_gari', tx.GARI_CALCA)]:
    t0 = time.time(); tx.fazer(n, c); print(n, 's', round(time.time() - t0, 1))
