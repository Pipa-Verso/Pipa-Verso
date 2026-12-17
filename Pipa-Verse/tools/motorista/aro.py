import bpy, numpy as np
from mathutils import Vector
o = bpy.data.objects["F_Object_46"]; M = o.matrix_world
P = np.array([tuple(M @ v.co) for v in o.data.vertices]); c = P.mean(axis=0)
_, _, Vt = np.linalg.svd(P - c); n = Vt[2]
h = (P - c) @ n; rp = np.linalg.norm((P - c) - np.outer(h, n), axis=1)
aro = rp > 0.14
print("vértices do aro", aro.sum(), "raio no plano: min %.4f máx %.4f" % (rp[aro].min(), rp[aro].max()), "altura fora do plano: %.4f..%.4f" % (h[aro].min(), h[aro].max()))
Rc = (rp[aro].min() + rp[aro].max()) / 2; tubo = max((rp[aro].max() - rp[aro].min()) / 2, (h[aro].max() - h[aro].min()) / 2)
print("círculo do aro: raio %.4f  tubo %.4f" % (Rc, tubo))
