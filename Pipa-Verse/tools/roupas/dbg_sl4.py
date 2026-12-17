import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import tenis_ref as R; importlib.reload(R)
bm = R._bm_de('Ref_slide_F_0_roupa'); ped = R._pedacos(bm)
for c in ped[:12]:
    a = np.array([v.co[:] for v in c]); print('PED', len(c), a.min(0).round(3), a.max(0).round(3))
