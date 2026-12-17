import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, ali_23 as A; importlib.reload(A)
c = A.Campo(A.VESTIDO)
for th in (0, 15, 30, 45, 60, 90, 270, 300, 330, 345):
    k = int(th / 0.5); zg = A.z_gola(A.VESTIDO, th)
    print(th, 'zg', round(zg, 3), 'rn', round(c.rn[k], 4), 'R@zg+.012', round(float(np.interp(zg + 0.012, c.z, c.pele[:, k])), 4), 'R@zg+.025', round(float(np.interp(zg + 0.025, c.z, c.pele[:, k])), 4), 'R@zg-.01', round(float(np.interp(zg - 0.01, c.z, c.pele[:, k])), 4))
