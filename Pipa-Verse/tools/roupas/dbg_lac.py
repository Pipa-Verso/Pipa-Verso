import bpy, bmesh, numpy as np, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import tenis_ref as R, camisa; importlib.reload(R)
bm = R._bm_de('Ref_tenis_F_0_roupa')
bmesh.ops.delete(bm, geom=[f for f in bm.faces if max(v.co.z for v in f.verts) < 0.020], context='FACES')
bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
ls = camisa.lacos_borda(bm)
for l in sorted(ls, key=len, reverse=True)[:12]:
    z = [v.co.z for v in l]; x = np.mean([v.co.x for v in l]); print('LAC', len(l), round(min(z), 3), round(np.mean(z), 3), round(max(z), 3), round(x, 3))
