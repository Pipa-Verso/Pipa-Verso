import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, preparar, ali_pesos as AP, camisa
for m in (pesos, P, preparar, AP): importlib.reload(m)
from mathutils.bvhtree import BVHTree
o = bpy.data.objects['A1_Jaqueta']; esq = bpy.data.objects['Esq_F']
AP.AXILA['teto'] = 0.0
AP.processar('A1_Jaqueta')
print('SEM braço', AP.medir_dentro('A1_Jaqueta', 'F', ('bracos_cima', 'bracos_frente')))
corpo = camisa.corpo_bvh()
pele = [bpy.data.objects[f'Corpo_F_{p}'] for p in ('3_pele', '6_pele')]
P.zerar(esq); cv0, _, _ = P.malha(o); P.aplicar(esq, 'bracos_cima'); cv, _, _ = P.malha(o); bv, bt = P.juntar(pele); bvh = BVHTree.FromPolygons(bv, bt)
for i, p in enumerate(cv):
    h = bvh.find_nearest(p); d = (p - h[0]).dot(h[1])
    if d < -0.003:
        h0 = corpo.find_nearest(o.data.vertices[i].co)
        print('pior', round(-d * 1000, 1), 'distância em repouso mm', round((o.data.vertices[i].co - h0[0]).dot(h0[1]) * 1000, 1), tuple(round(c, 3) for c in cv0[i]))
P.zerar(esq)
