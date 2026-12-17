import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P; importlib.reload(P)
from collections import Counter
gen = bpy.data.objects['Genies_teste']; esq = bpy.data.objects['Esq_F']; P.zerar(esq); P.preparar_genies(esq, gen)
pele = [bpy.data.objects[f'Corpo_F_{p}'] for p in ('3_pele', '6_pele')]; cam = bpy.data.objects['Camisa_gari']; cal = bpy.data.objects['Calca_gari']
bv, bt = P.juntar(pele); cv, ct, ce = P.malha(cam); kv, kt, _ = P.malha(cal)
S1 = P.cobertos(bv, cv, ct); S2 = P.cobertos(bv, kv, kt)
# grupo dominante de cada vértice do corpo (para dizer a região)
dom = []
for o in pele:
    nm = {g.index: g.name for g in o.vertex_groups}
    for v in o.data.vertices: dom.append(nm[max(v.groups, key=lambda g: g.weight).group] if v.groups else '?')
for ac, q in (('andar_jeito_1_APROVADA', 4), ('andar_apressado_APROVADA', 14), ('gari_varrer_APROVADA', 58), ('soco_direto_APROVADA', 0)):
    P.seguir(esq, gen, ac, q); b1 = P.juntar(pele)[0]; c1 = P.malha(cam)[0]; k1 = P.malha(cal)[0]
    f = P.furos(b1, S1, c1, ct); g = P.furos(b1, S2, k1, kt)
    print('ONDE', ac, q, 'camisa:', Counter(dom[i] for p, i in f if p > 0.005).most_common(5), [tuple(round(c,3) for c in bv[i]) for p, i in f[:2]])
    print('ONDE', ac, q, 'calça:', Counter(dom[i] for p, i in g if p > 0.005).most_common(5), [tuple(round(c,3) for c in bv[i]) for p, i in g[:2]])
P.zerar(esq)
