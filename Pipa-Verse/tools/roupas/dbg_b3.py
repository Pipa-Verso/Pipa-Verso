import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, blusa
for m in (camisa, camiseta, blusa): importlib.reload(m)
P = blusa.BABY
bm = camisa.base(P); camisa.endireitar_boca(bm, P, trecho=0.040); blusa.cintura(bm, P)
bm.faces.layers.int.new('peca')
blusa.gola_v(bm, P); camiseta.alisar_ombro(bm, P)
gola = max((l for l in camisa.lacos_borda(bm) if max(v.co.z for v in l) > 1.1), key=len)
print('laco', len(gola), 'saltos >1cm:', [(i, round((gola[i].co - gola[i-1].co).length, 4)) for i in range(len(gola)) if (gola[i].co - gola[i-1].co).length > 0.01])
pts, _ = blusa.curva_gola(gola, P)
print('pts', len(pts))
for i in list(range(8)) + list(range(len(pts) - 8, len(pts))): print(i, tuple(round(c, 4) for c in pts[i]))
bm.free()
