import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P
from mathutils.bvhtree import BVHTree
o = bpy.data.objects['A1_Calca']; esq = bpy.data.objects['Esq_F']; P.zerar(esq)
pele = [bpy.data.objects[f'Corpo_F_{p}'] for p in ('3_pele', '6_pele')]
cv0, _, ce = P.malha(o); P.aplicar(esq, 'passo'); cv, _, _ = P.malha(o); bv, bt = P.juntar(pele); bvh = BVHTree.FromPolygons(bv, bt)
nomes = {g.index: g.name for g in o.vertex_groups}
for i, p in enumerate(cv):
    h = bvh.find_nearest(p)
    if (p - h[0]).dot(h[1]) < -0.002:
        v = o.data.vertices[i]
        print('DENTRO', i, tuple(round(c, 3) for c in cv0[i]), sorted([(nomes[g.group], round(g.weight, 2)) for g in v.groups], key=lambda t: -t[1])[:3])
r = [((cv[a] - cv[b]).length / max(1e-6, (cv0[a] - cv0[b]).length), a) for a, b in ce if (cv0[a] - cv0[b]).length > 0.001]
r.sort(reverse=True)
for x, a in r[:8]: print('ESTICA', round(x, 2), tuple(round(c, 3) for c in cv0[a]))
P.zerar(esq)
