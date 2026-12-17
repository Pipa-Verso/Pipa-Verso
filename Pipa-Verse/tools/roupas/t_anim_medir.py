import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P; importlib.reload(P)
gen = bpy.data.objects['Genies_teste']
ACOES = ['gari_varrer_APROVADA', 'gari_andar_vassoura_APROVADA', 'andar_jeito_1_APROVADA', 'andar_apressado_APROVADA', 'pular_correndo_APROVADA',
         'soco_direto_APROVADA', 'subir_escada_andar_APROVADA', 'subir_escada_correr_v3_APROVADA', 'escalar_laje_APROVADA', 'cadeira_sentar', 'cadeira_sentado']
CJ = [('F', 'Esq_F', 'Camisa_gari', 'Calca_gari', 'Bone_gari'), ('M', 'Esq_M', 'Camisa_policial_M', 'Calca_policial_M', 'Bone_policial_M')]
for s, en, cn, kn, bn in CJ:
    esq = bpy.data.objects[en]; P.zerar(esq); print('MED encaixe', s, P.preparar_genies(esq, gen))
    pele = [bpy.data.objects[f'Corpo_{s}_{p}'] for p in ('3_pele', '6_pele')]
    cam, cal, bon = (bpy.data.objects[n] for n in (cn, kn, bn))
    bv, bt = P.juntar(pele); cv, ct, ce = P.malha(cam); kv, kt, ke = P.malha(cal); ov, ot, oe = P.malha(bon)
    S = {'corpo×camisa': (P.cobertos(bv, cv, ct), 'b', 'c'), 'corpo×calça': (P.cobertos(bv, kv, kt), 'b', 'k'),
         'calça×camisa': (P.cobertos(kv, cv, ct), 'k', 'c'), 'cabeça×boné': (P.cobertos(bv, ov, ot), 'b', 'o')}
    T = {'c': ct, 'k': kt, 'o': ot}
    for ac in ACOES:
        a = bpy.data.actions[ac]; f0, f1 = (int(x) for x in a.frame_range)
        pior = {k: (0, -1, 0) for k in S}; est = []
        for q in range(f0, f1 + 1, 2):
            P.seguir(esq, gen, ac, q)
            M = {'b': P.juntar(pele)[0], 'c': P.malha(cam)[0], 'k': P.malha(cal)[0], 'o': P.malha(bon)[0]}
            for k, (Sk, d, f) in S.items():
                fu = P.furos(M[d], Sk, M[f], T[f])
                if fu and fu[0][0] > pior[k][0]: pior[k] = (fu[0][0], q, len(fu))
            e = P.esticar(cv, M['c'], ce); e2 = P.esticar(kv, M['k'], ke)
            est.append((np.percentile(e, 99), np.percentile(e2, 99), q))
        e99 = max(est); print(f'MED {s} {ac}: ' + '  '.join(f'{k} {v[0]*1000:.1f}mm@q{v[1]}({v[2]})' if v[1] >= 0 else f'{k} 0' for k, v in pior.items())
                              + f' | esticar p99 camisa {max(x[0] for x in est):.2f} calça {max(x[1] for x in est):.2f}')
    P.zerar(esq)
