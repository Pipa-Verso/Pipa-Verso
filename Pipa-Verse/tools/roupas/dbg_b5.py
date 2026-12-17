import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, blusa
from mathutils import Vector
for m in (camisa, camiseta, blusa): importlib.reload(m)
P = blusa.BABY
def ruins(bm, et):
    bm.normal_update(); r = []
    for f in bm.faces:
        c = f.calc_center_median()
        if c.z < 0.95 and c.z > 0.70:
            fora = Vector((c.x, c.y - 0.02, 0)).normalized()
            if f.normal.dot(fora) < -0.2: r.append(tuple(round(x, 3) for x in c))
    print(et, len(r), r[:6])
bm = camisa.base(P); ruins(bm, 'base')
camisa.endireitar_boca(bm, P, trecho=0.040); blusa.cintura(bm, P); ruins(bm, 'cintura')
bl = [v for v in bm.verts if v.is_boundary and v.co.z < 0.8]
print('barra z', round(min(v.co.z for v in bl), 4), round(max(v.co.z for v in bl), 4))
bm.free()
