# Protótipo EXATO do empurrão por MALHA da CapaBarbeiroGravada (20/10/2026): ponto mais perto na malha deformada (triângulos
# do corpo+calça+bota que o jogo desenha; a pele debaixo da calça já vem recortada), lado pela normal do triângulo; quem
# estiver dentro ou a menos de 'folga' sai pela normal até 'folga'. Depois alisa o DESLOCAMENTO na região mexida e repete.
import numpy as np
from mathutils import Vector


def empurrar(arv, P, folga, alcance=0.06):
    Q = P.copy(); n = 0
    for i in range(len(P)):
        p = Vector(P[i]); c, nn, _, d = arv.find_nearest(p, alcance)
        if c is None: continue
        s = (p - c).dot(nn)
        if s < folga:
            q = c + nn * folga; Q[i] = (q.x, q.y, q.z); n += 1
    return Q, n


def empurrar_liso(arv, P, folga, E, voltas=6, aneis=4, lam=0.5):
    nV = len(P); P0 = P
    Q, _ = empurrar(arv, P, folga)
    mex = np.linalg.norm(Q - P, axis=1) > 5e-4; reg = mex.copy()
    for _ in range(aneis):
        r2 = reg.copy(); r2[E[:, 0]] |= reg[E[:, 1]]; r2[E[:, 1]] |= reg[E[:, 0]]; reg = r2
    deg = np.zeros(nV); np.add.at(deg, E[:, 0], 1); np.add.at(deg, E[:, 1], 1)
    for _ in range(voltas):
        D = Q - P0
        S = np.zeros_like(D); np.add.at(S, E[:, 0], D[E[:, 1]]); np.add.at(S, E[:, 1], D[E[:, 0]])
        D[reg] = D[reg] * (1 - lam) + (S / np.maximum(deg, 1)[:, None])[reg] * lam
        Q, _ = empurrar(arv, P0 + D, folga)
    return Q


def cutucar(BV, Q, T, sinal, folga, alcance=0.03):
    """Pontas do corpo (dedos, canela) que passam ENTRE os vértices do pano: cada vértice do corpo do lado de fora do pano
    (normal do pano para fora = sinal) empurra os 3 vértices do triângulo do pano mais perto, pela normal, até 'folga'."""
    from mathutils.bvhtree import BVHTree
    cap = BVHTree.FromPolygons([Vector(p) for p in Q], T.tolist(), epsilon=0.0)
    D = np.zeros_like(Q); W = np.zeros(len(Q)); n = 0
    for v in BV:
        c, nn, fi, d = cap.find_nearest(v, alcance)
        if c is None: continue
        nn = nn * sinal; s = (v - c).dot(nn)
        if -folga < s < 0.02:
            a, b, cc = T[fi]; mv = (s + folga) * np.array(nn)
            for j in (a, b, cc):
                if np.linalg.norm(mv) > np.linalg.norm(D[j]): D[j] = mv
            n += 1
    return Q + D, n


def empurrar_liso2(arv, BV, P, T, sinal, folga, E, voltas=6, aneis=4, lam=0.5):
    nV = len(P); P0 = P
    Q, _ = empurrar(arv, P, folga); Q, _ = cutucar(BV, Q, T, sinal, folga)
    mex = np.linalg.norm(Q - P, axis=1) > 5e-4; reg = mex.copy()
    for _ in range(aneis):
        r2 = reg.copy(); r2[E[:, 0]] |= reg[E[:, 1]]; r2[E[:, 1]] |= reg[E[:, 0]]; reg = r2
    deg = np.zeros(nV); np.add.at(deg, E[:, 0], 1); np.add.at(deg, E[:, 1], 1)
    for _ in range(voltas):
        D = Q - P0
        S = np.zeros_like(D); np.add.at(S, E[:, 0], D[E[:, 1]]); np.add.at(S, E[:, 1], D[E[:, 0]])
        D[reg] = D[reg] * (1 - lam) + (S / np.maximum(deg, 1)[:, None])[reg] * lam
        Q = limitar(P0 + D, P0, E, reg)
        Q, _ = empurrar(arv, Q, folga); Q, _ = cutucar(BV, Q, T, sinal, folga)
    return Q


def limitar(Q, P0, E, reg, maxr=1.2, it=4):
    """Nada estica mais que 'maxr' x a aresta gravada (tecido não é elástico): puxa as pontas de volta, só na região mexida."""
    L0 = np.linalg.norm(P0[E[:, 0]] - P0[E[:, 1]], axis=1)
    for _ in range(it):
        Dv = Q[E[:, 1]] - Q[E[:, 0]]; L = np.linalg.norm(Dv, axis=1) + 1e-12
        exc = np.maximum(L - maxr * L0, 0) / L
        wa = reg[E[:, 0]].astype(float); wb = reg[E[:, 1]].astype(float); s = wa + wb; s[s == 0] = 1
        corr = Dv * (exc / s)[:, None]
        acc = np.zeros_like(Q); cnt = np.zeros(len(Q))
        np.add.at(acc, E[:, 0], corr * wa[:, None]); np.add.at(acc, E[:, 1], -corr * wb[:, None])
        np.add.at(cnt, E[:, 0], wa * (exc > 0)); np.add.at(cnt, E[:, 1], wb * (exc > 0))
        Q = Q + acc / np.maximum(cnt, 1)[:, None]
    return Q
