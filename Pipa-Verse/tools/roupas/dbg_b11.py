import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, blusa
for m in (camisa, camiseta, blusa): importlib.reload(m)
bm = blusa.montar(); bm.free()
r = lambda v: tuple(round(c, 3) for c in v)
for i, p, n, d, R in blusa.DBG: print(i, 'p', r(p), 'N', r(n), 'D', r(d), 'R', r(R))
