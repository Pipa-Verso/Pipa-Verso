import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import ali_pesos as AP, foto, poses as P; importlib.reload(AP); importlib.reload(foto)
from mathutils.bvhtree import BVHTree
o = bpy.data.objects['A1_Calca']; esq = bpy.data.objects['Esq_F']; P.zerar(esq)
pele = [bpy.data.objects[f'Corpo_F_{p}'] for p in ('3_pele', '6_pele')]
cv0, _, ce = P.malha(o)
for ps in ('passo', 'agachar'):
    P.aplicar(esq, ps); cv, _, _ = P.malha(o); bv, bt = P.juntar(pele); bvh = BVHTree.FromPolygons(bv, bt)
    zs = [round(cv0[i].z, 2) for i, p in enumerate(cv) if (lambda h: (p - h[0]).dot(h[1]) < -0.002)(bvh.find_nearest(p))]
    from collections import Counter; print(ps, 'dentro por altura (repouso):', sorted(Counter(zs).items())[:20])
    r = sorted([((cv[a] - cv[b]).length / (cv0[a] - cv0[b]).length, a) for a, b in ce if (cv0[a] - cv0[b]).length > 0.001], reverse=True)[:5]
    print(ps, 'esticadas:', [(round(x, 1), tuple(round(c, 3) for c in cv0[a])) for x, a in r])
P.zerar(esq)
foto.hdri()
AP.fotos_pose('A1_Calca', ('agachar',), tipo='baixo')
