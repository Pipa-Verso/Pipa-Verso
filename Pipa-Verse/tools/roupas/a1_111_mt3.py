import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, ali_pesos as AP
for m in (pesos, P, AP): importlib.reload(m)
src = bpy.data.objects['A11_Moletom']
from mathutils.bvhtree import BVHTree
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
for mix, zt, zb, teto, meia in ((True, 0.82, 0.70, 0.8, 0.10), (True, 0.84, 0.72, 1.0, 0.06), (False, 0.84, 0.70, 0.8, 0.04)):
    t = src.copy(); t.data = src.data.copy(); t.name = 'A11_teste_pesos'; src.users_collection[0].objects.link(t)
    if mix: pesos.misturar_corpo(t, perto=0.03, longe=0.06, zmax=0.82)
    pesos.barra_no_colo(t, z_topo=zt, z_barra=zb, teto=teto, meia=meia); pesos.limpar_pesos(t, suaviza=1)
    print('TESTE', mix, zt, zb, teto, meia, AP.medir_dentro(t.name, 'F', ('passo', 'agachar')))
    print('   piores', onde(t, 'agachar')[:6])
    bpy.data.objects.remove(t)
