import bpy, bmesh, sys, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa
o = bpy.data.objects['Short_teste']; bm = bmesh.new(); bm.from_mesh(o.data)
for l in camisa.lacos_borda(bm):
    c = np.mean([v.co for v in l], 0); print(len(l), np.round(c, 3))
nm = [e for e in bm.edges if len(e.link_faces) > 2]; print('não-manifold', len(nm))
bm.free()
