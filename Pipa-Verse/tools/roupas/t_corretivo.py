import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P, corretivo as C, foto; importlib.reload(P); importlib.reload(C); importlib.reload(foto)
gen = bpy.data.objects['Genies_teste']
ACOES = ['andar_jeito_1_APROVADA', 'andar_apressado_APROVADA', 'gari_varrer_APROVADA', 'pular_correndo_APROVADA', 'subir_escada_andar_APROVADA',
         'subir_escada_correr_v3_APROVADA', 'escalar_laje_APROVADA', 'cadeira_sentar', 'cadeira_sentado', 'soco_direto_APROVADA']
for s, en, cn, kn in [('F', 'Esq_F', 'Camisa_gari', 'Calca_gari'), ('M', 'Esq_M', 'Camisa_policial_M', 'Calca_policial_M')]:
    esq = bpy.data.objects[en]; cam = bpy.data.objects[cn]; cal = bpy.data.objects[kn]
    print('COR formas', s, C.fazer(cn, kn, en))
    P.zerar(esq); C.aplicar_pesos(cam, esq)
    regiao = [v.index for v in cam.data.vertices if v.co.z < 0.80]
    kv, kt, _ = P.malha(cal); cv, ct, ce = P.malha(cam)
    print('COR repouso dentro', len(C.dentro(cv, kv, kt, regiao)), 'pesos', C.pesos_corretivos(esq))
    P.preparar_genies(esq, gen)
    for ac in ACOES:
        a = bpy.data.actions[ac]; f0, f1 = (int(x) for x in a.frame_range); pior = (0, -1, 0, None); pior0 = (0, -1)
        for q in range(f0, f1 + 1, 2):
            P.seguir(esq, gen, ac, q)
            for k in cam.data.shape_keys.key_blocks[1:]: k.value = 0
            k0 = P.malha(cal)[0]; c0 = P.malha(cam)[0]; d0 = C.dentro(c0, k0, kt, regiao)
            if d0 and d0[0][0] > pior0[0]: pior0 = (d0[0][0], q)
            w = C.aplicar_pesos(cam, esq); c1 = P.malha(cam)[0]; d1 = C.dentro(c1, k0, kt, regiao)
            if d1 and d1[0][0] > pior[0]: pior = (d1[0][0], q, len(d1), {k: round(v, 2) for k, v in w.items()})
        print(f'COR {s} {ac}: sem forma {pior0[0]*1000:.1f}mm@q{pior0[1]} | com forma {pior[0]*1000:.1f}mm@q{pior[1]} ({pior[2]} vért.) pesos {pior[3]}')
    P.zerar(esq); C.aplicar_pesos(cam, esq)
