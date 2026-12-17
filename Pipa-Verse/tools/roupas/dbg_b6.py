import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, blusa
from mathutils import Vector
for m in (camisa, camiseta, blusa): importlib.reload(m)
P = blusa.BABY
bm = camisa.base(P); camisa.endireitar_boca(bm, P, trecho=0.040); blusa.cintura(bm, P)
bm.faces.layers.int.new('peca'); blusa.gola_v(bm, P); camiseta.alisar_ombro(bm, P)
bm.normal_update(); r = []
for f in bm.faces:
    c = f.calc_center_median()
    if c.z > 1.03 and c.y < 0:
        if f.normal.y > 0.1: r.append((tuple(round(x, 3) for x in c), round(f.normal.y, 2)))
print('faces viradas na frente alta', len(r), r[:10])
