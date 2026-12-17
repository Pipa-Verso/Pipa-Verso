import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import tenis_ref as R; importlib.reload(R)
bm = R._bm_de('Ref_tenis_F_0_roupa'); ped = R._pedacos(bm)
print('N', len(ped))
for c in ped:
    a = np.array([v.co[:] for v in c])
    if a[:, 0].mean() < 0: continue
    print('PED %5d  x %.3f..%.3f  y %.3f..%.3f  z %.3f..%.3f' % (len(c), *a[:, 0].min(keepdims=1), a[:, 0].max(), a[:, 1].min(), a[:, 1].max(), a[:, 2].min(), a[:, 2].max()))
