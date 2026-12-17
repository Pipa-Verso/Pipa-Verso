import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, blusa
for m in (camisa, camiseta, blusa): importlib.reload(m)
P = blusa.BABY
bm = camisa.base(P); camisa.endireitar_boca(bm, P, trecho=0.040); blusa.cintura(bm, P)
bm.faces.layers.int.new('peca')
g = blusa.gola_v(bm, P)
for v in sorted(g, key=lambda v: v.co.x):
    if v.co.z < 1.10 and v.co.y < 0: print(tuple(round(c, 4) for c in v.co))
bm.free()
