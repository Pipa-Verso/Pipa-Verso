import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, blusa
for m in (camisa, blusa): importlib.reload(m)
P = blusa.BABY
bm = camisa.base(P)
for et in ('base', 'endireitada'):
    if et == 'endireitada': camisa.endireitar_boca(bm, P, trecho=0.040)
    for l in camisa.lacos_borda(bm):
        c = np.mean([v.co for v in l], 0)
        if abs(c[0]) < 0.15: continue
        lado = 1 if c[0] > 0 else -1; S, ax, L = camisa.eixo_braco(lado); s = [(np.array(v.co) - S) @ ax for v in l]
        print(et, lado, len(l), 's', round(min(s), 4), round(max(s), 4), 'x min', round(min(abs(v.co.x) for v in l), 4), 'S', np.round(S, 3), 'ax', np.round(ax, 2))
bm.free()
