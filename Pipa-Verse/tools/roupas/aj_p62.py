import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P, ali_pesos as AP, pesos, preparar as PR; importlib.reload(AP)
esq = bpy.data.objects['Esq_F']
for nome in ('Corpo_F_6_pele', 'Corpo_F_3_pele'):
    o = bpy.data.objects[nome]; P.zerar(esq); v0, _, ed = P.malha(o); P.aplicar(esq, 'bracos_cima'); v1, _, _ = P.malha(o)
    sel = [(a, b) for a, b in ed if abs(v0[a].x) > 0.08 and 0.90 < v0[a].z < 1.22]
    r = np.array([(v1[a] - v1[b]).length / (v0[a] - v0[b]).length for a, b in sel if (v0[a] - v0[b]).length > 0.001])
    print('PELE', nome, 'axila/ombro esticar p99', round(float(np.percentile(r, 99)), 2) if len(r) else '-', 'max', round(float(r.max()), 2) if len(r) else '-')
# molde do catálogo (camisa social, já no Esq_F com os pesos do Genies)
print('REF camisa', PR.medir('Ref_camisa_social_F_0_roupa', 'F', ('bracos_cima',)), AP.medir_dentro('Ref_camisa_social_F_0_roupa', 'F', ('bracos_cima',)))
P.zerar(esq)
