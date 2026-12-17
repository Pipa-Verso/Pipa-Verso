import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P, foto; importlib.reload(P); importlib.reload(foto)
FOTOS = False
CJ = [('F', 'Esq_F', 'Camisa_gari', 'Calca_gari', 'Bone_gari', ['Corpo_F', 'Gari'], 0.0),
      ('M', 'Esq_M', 'Camisa_policial_M', 'Calca_policial_M', 'Bone_policial_M', ['Corpo_M', 'Policial'], 1.2)]
foto.hdri()
for s, en, cn, kn, bn, cols, x0 in CJ:
    esq = bpy.data.objects[en]; P.zerar(esq)
    pele = [bpy.data.objects[f'Corpo_{s}_{p}'] for p in ('3_pele', '6_pele')]
    cam, cal, bon = (bpy.data.objects[n] for n in (cn, kn, bn))
    bv, bt = P.juntar(pele); cv, ct, ce = P.malha(cam); kv, kt, ke = P.malha(cal); ov, ot, oe = P.malha(bon)
    S1 = P.cobertos(bv, cv, ct); S2 = P.cobertos(bv, kv, kt); S3 = P.cobertos(kv, cv, ct); S4 = P.cobertos(bv, ov, ot)
    print(f'REPOUSO {s}: cobertos camisa {len(S1)} calca {len(S2)} calca-sob-camisa {len(S3)} cabeca-sob-bone {len(S4)}')
    base = {'corpo×camisa': P.furos(bv, S1, cv, ct), 'corpo×calça': P.furos(bv, S2, kv, kt), 'calça×camisa': P.furos(kv, S3, cv, ct), 'cabeça×boné': P.furos(bv, S4, ov, ot)}
    print(f'  repouso furos', {k: len(v) for k, v in base.items()})
    for nome in P.POSES:
        P.aplicar(esq, nome)
        bv1, _ = P.juntar(pele); cv1, _, _ = P.malha(cam); kv1, _, _ = P.malha(cal); ov1, _, _ = P.malha(bon)
        r = {'corpo×camisa': P.furos(bv1, S1, cv1, ct), 'corpo×calça': P.furos(bv1, S2, kv1, kt), 'calça×camisa': P.furos(kv1, S3, cv1, ct), 'cabeça×boné': P.furos(bv1, S4, ov1, ot)}
        txt = '  '.join(f'{k} {len(v)} (máx {v[0][0]*1000:.1f} mm)' if v else f'{k} 0' for k, v in r.items())
        ec = P.esticar(cv, cv1, ce); ek = P.esticar(kv, kv1, ke)
        print(f'POSE {s} {nome}: {txt}')
        print(f'   esticar camisa p1 {np.percentile(ec,1):.2f} p99 {np.percentile(ec,99):.2f} min {ec.min():.2f} max {ec.max():.2f} | calça p1 {np.percentile(ek,1):.2f} p99 {np.percentile(ek,99):.2f} min {ek.min():.2f} max {ek.max():.2f}')
        ia = int(np.argmax([(kv1[a]-kv1[b]).length/max(1e-6,(kv[a]-kv[b]).length) if (kv[a]-kv[b]).length>0.001 else 0 for a,b in ke])); print('   calça pior aresta', tuple(round(c,3) for c in kv[ke[ia][0]]))
        for k, v in r.items():
            if v and v[0][0] > 0.002:
                src = bv1 if k != 'calça×camisa' else kv1
                print(f'   pior {k}:', [tuple(round(c, 3) for c in src[i]) for p, i in v[:3]])
        if FOTOS:
            foto.ver(f'pose_{s}_{nome}', cols, '34', perto=((x0, 0, 0.85), 2.0))
    P.zerar(esq)
