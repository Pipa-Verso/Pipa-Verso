import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P
from mathutils.bvhtree import BVHTree
importlib.reload(P)
def onde(o, ps):
    esq = bpy.data.objects['Esq_F']; P.zerar(esq)
    pele = [bpy.data.objects[f'Corpo_F_{p}'] for p in ('3_pele', '6_pele')]
    cv0, _, _ = P.malha(o); P.aplicar(esq, ps)
    bv, bt = P.juntar(pele); bvh = BVHTree.FromPolygons(bv, bt); cv, _, _ = P.malha(o)
    out = []
    for i, p in enumerate(cv):
        h = bvh.find_nearest(p)
        if h[0] is not None and (p - h[0]).dot(h[1]) < -0.002: out.append((round(-(p - h[0]).dot(h[1]) * 1000, 1), tuple(round(c, 3) for c in cv0[i])))
    P.zerar(esq); out.sort(reverse=True); return out
import collections
r = onde(bpy.data.objects['A1_Calca'], 'agachar')
print(len(r), r[:10]); print(collections.Counter((round(c[1][2], 2), 'frente' if c[1][1] < 0.03 else 'tras') for c in r).most_common(10))
for n in ('A9_Calca_azul', 'A11_Calca', 'A7_Calca_Preta'):
    if bpy.data.objects.get(n):
        import ali_pesos as AP; print('REF', n, AP.medir_dentro(n, 'F', ('agachar',)))
