import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, blusa
from mathutils.bvhtree import BVHTree
for m in (camisa, camiseta, blusa): importlib.reload(m)
P = blusa.BABY
bm = camisa.base(P); camisa.endireitar_boca(bm, P, trecho=0.040); blusa.cintura(bm, P)
bm.faces.layers.int.new('peca'); blusa.gola_v(bm, P); camiseta.alisar_ombro(bm, P)
pts, _ = blusa.curva_gola_medida(P, camisa.corpo_bvh(), BVHTree.FromBMesh(bm))
# maiores ângulos de dobra da curva (kinks)
ang = []
for i in range(1, len(pts) - 1):
    a = (pts[i] - pts[i-1]).normalized(); b = (pts[i+1] - pts[i]).normalized(); ang.append((round(np.degrees(np.arccos(max(-1, min(1, a.dot(b))))), 1), i, tuple(round(c, 3) for c in pts[i])))
print(sorted(ang, reverse=True)[:8])
bm.free()
