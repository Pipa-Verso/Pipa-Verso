import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, ali_23 as A; importlib.reload(A)
c = A.Campo(A.VESTIDO)
for z in np.arange(0.60, 1.13, 0.02):
    i = int(round((z - c.z[0]) / 0.004))
    print(round(z, 2), ' '.join(f"{th}:{c.pele[i, int(th/0.5)]:.3f}/{c.r[i, int(th/0.5)]:.3f}" for th in (0, 20, 45, 70, 90, 270, 315, 340)))
