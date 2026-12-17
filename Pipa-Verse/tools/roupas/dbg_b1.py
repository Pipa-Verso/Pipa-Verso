import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, blusa
for m in (camisa, camiseta, blusa): importlib.reload(m)
P = blusa.BABY
bm = camisa.base(P)
for lado in (1, -1):
    S, ax, L = camisa.eixo_braco(lado); print('lado', lado, 'L', round(L, 3), 's_fim', round(P['manga'] * L, 3))
for l in camisa.lacos_borda(bm):
    c = np.mean([v.co for v in l], 0); lado = 1 if c[0] > 0 else -1
    S, ax, L = camisa.eixo_braco(lado); s = [ (np.array(v.co) - S) @ ax for v in l]
    print(len(l), c.round(3), 's', round(np.mean(s), 3), round(min(s), 3), round(max(s), 3))
camisa.endireitar_boca(bm, P, trecho=0.040)
for l in camisa.lacos_borda(bm):
    c = np.mean([v.co for v in l], 0); lado = 1 if c[0] > 0 else -1
    S, ax, L = camisa.eixo_braco(lado); s = [ (np.array(v.co) - S) @ ax for v in l]
    print('dep', len(l), c.round(3), 's', round(np.mean(s), 3), round(min(s), 3), round(max(s), 3))
bm.free()
