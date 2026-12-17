# -*- coding: utf-8 -*-
# P04: cadeira de plástico (malha ABERTA) com a regra do jogo (Objetos.MedirCadeira: escala 0,85–1,0, alarga até 1,3× entre os braços,
# recua até 10 cm) e o corpo com a perna medida; dentro = face de trás (raio do vértice p/ cima e p/ a frente acha a face por trás < 6 cm).
import sys, math, numpy as np
sys.path.insert(0, "."); import prova_assentos as A, prova_bancos as PB
P0, T = A.ler_cadeira(); P0 = P0 - np.array([0, P0[:, 1].min(), 0])
cen = (P0.min(0) + P0.max(0)) / 2; P0 = P0 - np.array([cen[0], 0, cen[2]])
print("cadeira: caixa", P0.min(0).round(3), P0.max(0).round(3))
def preparar(s, k):
    P = P0 * np.array([s * k, s, s]); g = PB.Grade(P, T); fd = A.FaceDeTras(P, T)
    zs = np.linspace(P[:, 2].min(), P[:, 2].max(), 80)
    hs = [g.consultar((0.0, P[:, 1].max() * 0.62, z))[1] for z in zs]
    ass = [(z, h) for z, h in zip(zs, hs) if h > -np.inf and h > 0.2]
    topo = float(np.median([h for _, h in ass])); enc = [z for z, h in zip(zs, hs) if h > -np.inf and h > topo + 0.15]
    Fz = 1.0 if (np.mean(enc) if enc else 0) < 0 else -1.0
    borda = max(z for z, _ in ass) if Fz > 0 else min(z for z, _ in ass)
    return P, g, fd, topo, Fz, borda
for cn, (coxa, canela, pe, torn) in A.CORPOS.items():
    achou = None
    for s in (1.0, 0.95, 0.9, 0.85):
        for k in np.arange(1.0, 1.31, 0.05):
            P, g, fd, topo, Fz, borda = preparar(s, k); F = np.array([0, 0, Fz])
            caps = A.capsulas(coxa, canela, pe, torn, 0.10, topo)
            dentro = lambda w: fd.atras(np.asarray(w, float), np.array([0, 1.0, 0])) or fd.atras(np.asarray(w, float), F)
            r = A.busca(dentro, lambda w: g.topo_abaixo(w, 0.30), caps, np.array([0, topo, borda]), F, topo, 0.0, teto=0.32)
            if r["dentro"] != 0: continue
            nac = A.assento_no_corpo(P, caps[0], r["R"], r["org"], r["subida"], r["frente"])
            sp = A.pes(coxa, canela, pe, torn, r["yq"] + r["subida"], 0.0)
            achou = (s, k, r, nac, sp, topo); break
        if achou: break
    if not achou: print(cn, "SEM SOLUÇÃO"); continue
    s, k, r, nac, sp, topo = achou
    print(f"{cn}: cadeira escala {s:.2f} largura {k:.2f} assento {topo:.3f} m | 0 vértices do corpo atrás de face | cadeira no corpo {nac} | subida {r['subida']*100:.1f} cm frente {r['frente']*100:.0f} cm bumbum {r['bumbum']*1000:.1f} mm | pés {'NO CHÃO' if sp[0] <= 0.008 else 'pendurado'} sobra {sp[0]*1000:.0f} mm ponta {sp[2]:.0f}°")
