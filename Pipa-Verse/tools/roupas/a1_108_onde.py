import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, ali_pesos as AP
from mathutils.bvhtree import BVHTree
for m in (pesos, P, AP): importlib.reload(m)
src = bpy.data.objects['A11_Moletom']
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
for teto in (0.0, 0.6):
    t = src.copy(); t.data = src.data.copy(); t.name = 'A11_teste_pesos'; src.users_collection[0].objects.link(t)
    if teto: pesos.barra_no_colo(t, z_topo=0.80, z_barra=0.66, teto=teto); pesos.limpar_pesos(t, suaviza=1)
    r = onde(t, 'agachar'); print('teto', teto, len(r)); print(r[:12])
    import collections
    print('faixas z', collections.Counter(round(c[1][2], 2) for c in r).most_common(8))
    print('y<0 (frente)', sum(1 for c in r if c[1][1] < 0), 'lados |x|>0.1', sum(1 for c in r if abs(c[1][0]) > 0.1))
    bpy.data.objects.remove(t)
