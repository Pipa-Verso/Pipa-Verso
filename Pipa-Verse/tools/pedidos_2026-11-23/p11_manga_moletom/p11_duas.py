# P11 (25/11/2026, retomada) — resolvedor das DUAS restrições juntas, nos quadros reais do jogo, com a régua exata
# (p11_menino: forma menino + ossos rígidos do quadro; pele conferida contra a pele real gravada a 0,01 mm):
#   C1  toda a faixa da axila/manga fica a >= FOLGA (3 mm) FORA da pele posada, em todos os quadros (e no repouso);
#   C2  a manga fica FORA do tronco da própria peça (régua dura: só os vértices da costura ficam de fora da conta).
# Ferramentas: FORMA (posição de repouso dos vértices da faixa) + PESOS (a faixa passa a seguir os pesos da pele no ponto
# mais perto: a parede da manga anda com o braço, a parede do tronco anda com o tronco — a pele não entra na pele).
# Método: projeções repetidas. Em cada quadro, cada vértice que viola C1/C2 recebe a correção mínima no espaço da pose; ela é
# levada ao repouso pela inversa da transformação do vértice naquele quadro; a média entre os quadros é aplicada e o campo de
# deslocamento é alisado (o pano não faz bico). Fora da faixa livre nada mexe.
# Uso: python p11_duas.py <entrada.npz> <saida.npz> [--completo]     (parâmetros por variável de ambiente, ver PADRAO)
import sys, os, numpy as np
from scipy.spatial import cKDTree
import scipy.sparse as sp, scipy.sparse.linalg as spl
AQ = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQ)
import p11_medir as pm, p11_menino as mn, p11_asset
from p11_forma import Soldada, suave, BRACO, relaxar
tr = pm.tr; pele = tr.pele
PADRAO = dict(FOLGA=0.003, FOLGA_G=0.0015, X1=0.30, ITS=60, MU=0.25, PASSO=0.7, FINAL=8, PELE_W=1.0, G0=-0.15, G1=0.5, RELAX=0, DIV=0.5, SUAVE=1, L1=0.004, L2=0.013, GANHO=1.3, K=1.0, OMBRO=1, POS_RELAX=8, DUAS_PELES=1, POT=2.0, MODO_PASSO=1, PASSO_MM=2.0, VOLTAS=90, ALISA_PASSO=3, MU_T=0.10, A_MIN=0.64, A_MAX=1.52, DURA=0, PESOS_CADA=4, RELAXES=4, LARGO=0, REGRA_BT=0, DMAX=0.0, PESO_FINO=0.0)


def top4(D):
    I = np.argsort(-D, axis=1)[:, :4]; W = np.take_along_axis(D, I, 1); W = W / W.sum(1, keepdims=True)
    out = np.zeros_like(D); np.put_along_axis(out, I, W, 1); return out


class PeleQuadro:
    """Pele posada num quadro: ponto mais perto e distância com sinal (positiva = fora)."""
    def __init__(s, S, T=None):
        s.S = S; T = pele.tri if T is None else T; s.T = T; s.cen = S[T].mean(1); s.kd = cKDTree(s.cen)
        n = np.cross(S[T[:, 1]] - S[T[:, 0]], S[T[:, 2]] - S[T[:, 0]]); s.n = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    def alvo(s, P, folga, k=12):
        """-> (ponto-alvo = ponto mais perto desta pele + folga para fora pela normal do triângulo, distância ao ponto mais perto)."""
        _, J = s.kd.query(P, k=k); A = np.zeros((len(P), 3)); dist = np.zeros(len(P))
        for i, p in enumerate(P):
            best = None
            for j in J[i]:
                c = tr.ponto_tri(p, *s.S[s.T[j]]); d = np.linalg.norm(c - p)
                if best is None or d < best[0]: best = (d, c, j)
            d, c, j = best; A[i] = c + s.n[j] * SINAL * folga; dist[i] = d
        return A, dist
    def perto(s, P, k=12):
        """-> (distância com sinal, ponto mais perto, normal de fora) por ponto."""
        _, J = s.kd.query(P, k=k); sd = np.zeros(len(P)); C = np.zeros((len(P), 3)); N = np.zeros((len(P), 3))
        for i, p in enumerate(P):
            best = None
            for j in J[i]:
                c = tr.ponto_tri(p, *s.S[s.T[j]]); d = np.linalg.norm(c - p)
                if best is None or d < best[0]: best = (d, c, j)
            d, c, j = best; v = p - c; sinal = 1.0 if v @ s.n[j] * SINAL >= 0 else -1.0
            sd[i] = sinal * d; C[i] = c; N[i] = (v / d * sinal) if d > 1e-7 else s.n[j] * SINAL
        return sd, C, N


SINAL = 1.0


def calcular(z, bp, log=print, **kw):
    global SINAL
    P = dict(PADRAO); P.update(kw); X1 = P["X1"]
    s = Soldada(z, bp); R0 = s.R.copy(); D0 = s.D.copy(); x = np.abs(R0[:, 0]); y = R0[:, 1]
    m = s.malha(); po = m.po; cls0 = m.cls.copy(); quadros = pm.quadros(); wbraco = D0[:, BRACO].sum(1); nb = m.nb
    def radial(i):
        a, b = (po[8], po[21]) if R0[i, 0] < 0 else (po[12], po[16])
        e = (b - a) / np.linalg.norm(b - a); r = R0[i] - a; r = r - e * (r @ e); return r / max(np.linalg.norm(r), 1e-9)
    # ---------------------------------------------------------------- faixa (máscara 0..1): quanto cada vértice segue a pele / pode mexer
    cosb = np.array([-(radial(i)[1]) for i in range(s.nv)])
    f_manga = (wbraco > 0.5) * suave(x, 0.13, 0.15) * (1 - suave(x, X1 - 0.045, X1)) * suave(cosb, P["G0"], P["G1"]) * (y > 0.88)
    f_tronco = (wbraco <= 0.5) * suave(x, 0.095, 0.125) * (x <= 0.24) * suave(y, 0.86, 0.91) * (1 - suave(y, 1.035, 1.07))
    masc = np.maximum(f_manga, f_tronco)
    for _ in range(3):                                            # borda macia
        n_ = masc.copy()
        for i in range(s.nv):
            if len(s.viz[i]): n_[i] = 0.5 * masc[i] + 0.5 * masc[s.viz[i]].mean()
        masc = np.maximum(n_ * (masc > 0), 0)
    # bordas da peça (gola, punho, barra) nunca mexem
    from collections import Counter
    ce = Counter()
    for t in s.tri:
        for k in range(3): ce[tuple(sorted((t[k], t[(k + 1) % 3])))] += 1
    borda = np.zeros(s.nv, bool)
    for (i, j), n in ce.items():
        if n == 1: borda[i] = borda[j] = True
    masc[borda] = 0
    livre = masc > 0.02
    if P.get("LARGO", 0) > 0:
        # faixa LIVRE mais larga que a dos pesos: mais pano em volta da cava pode acompanhar (senão os triângulos vizinhos esticam)
        l_manga = (wbraco > 0.5) * suave(x, 0.13, 0.15) * (1 - suave(x, X1 - 0.03, X1 + 0.015)) * suave(cosb, -0.75, -0.2) * (y > 0.88)
        l_tronco = (wbraco <= 0.5) * suave(x, 0.06, 0.10) * (x <= 0.24) * suave(y, 0.80, 0.88) * (1 - suave(y, 1.06, 1.10))
        livre = (np.maximum(masc, np.maximum(l_manga, l_tronco)) > 0.02) & ~borda
    F = np.where(livre)[0]
    # máscara SÓ DE PESOS (a forma não mexe): a manga inteira em volta do braço e a capa do ombro também seguem a pele
    masc_w = masc.copy()
    if P["OMBRO"] > 0:
        w_manga = (wbraco > 0.5) * suave(x, 0.13, 0.15) * (1 - suave(x, X1 - 0.045, X1)) * (y > 0.88)
        w_ombro = suave(x, 0.085, 0.11) * (x <= 0.24) * suave(y, 1.03, 1.07) * (y < 1.19)
        mw = np.maximum(w_manga, w_ombro)
        for _ in range(3):
            n_ = mw.copy()
            for i in range(s.nv):
                if len(s.viz[i]): n_[i] = 0.5 * mw[i] + 0.5 * mw[s.viz[i]].mean()
            mw = n_ * (mw > 0)
        mw[borda] = 0; masc_w = np.maximum(masc, mw)
    FW = np.where(masc_w > 0.02)[0]
    log(f"faixa: {len(F)} vértices livres ({int((masc > 0.5).sum())} no núcleo); esq {int((R0[F, 0] < 0).sum())}, dir {int((R0[F, 0] > 0).sum())}")
    # ---------------------------------------------------------------- pele: repouso (pesos) e quadros (restrição)
    ps = (np.abs(pele.R[:, 0]) > 0.07) & (pele.R[:, 1] > 0.80) & (pele.R[:, 1] < 1.20); Ts = pele.tri[ps[pele.tri].all(1)]
    cenS = pele.R[Ts].mean(1); kdS = cKDTree(cenS); par = pm.quadros.par
    # pele do BRAÇO e pele do TRONCO separadas (pelo osso dominante): a transição braço/tronco dos pesos sai das duas
    domS = np.argmax(pele.D, 1); braS = np.abs(pele.po[domS][:, 0]) > 0.12
    Ta_ = Ts[braS[Ts].all(1)]; Tt_ = Ts[(~braS)[Ts].all(1)]
    kdA = cKDTree(pele.R[Ta_].mean(1)); kdT = cKDTree(pele.R[Tt_].mean(1))
    def _perto(p, T_, kd):
        _, js = kd.query(p, k=16); best = None
        for j in js:
            c = tr.ponto_tri(p, *pele.R[T_[j]]); d = np.linalg.norm(c - p)
            if best is None or d < best[0]: best = (d, j, c)
        d, j, c = best; ta, tb, tc = pele.R[T_[j]]; v0, v1, v2 = tb - ta, tc - ta, c - ta
        d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1; den = d00 * d11 - d01 * d01
        bv = (d11 * d20 - d01 * d21) / den; bw = (d00 * d21 - d01 * d20) / den; bar = (1 - bv - bw, bv, bw); row = np.zeros(nb)
        for k in range(3):
            for b_ in np.where(pele.D[T_[j][k]] > 0)[0]:
                if par[b_] >= 0: row[par[b_]] += bar[k] * pele.D[T_[j][k], b_]
        return d, (row / row.sum() if row.sum() > 0.5 else None)
    def pesos(R):
        """Pesos da faixa = pesos da PELE: os da pele do braço no ponto mais perto e os da pele do tronco no ponto mais perto,
        misturados pela distância (quem está rente ao braço anda com o braço, quem está rente ao tronco anda com o tronco,
        o fundo da cava fica no meio do vão). Fora da faixa: os pesos originais."""
        D = D0.copy()
        if P["PELE_W"] <= 0: return D
        for i in FW:
            if P["DUAS_PELES"] > 0:
                da, ra = _perto(R[i], Ta_, kdA); dt, rt = _perto(R[i], Tt_, kdT)
                if ra is None and rt is None: continue
                if ra is None: row = rt
                elif rt is None: row = ra
                else:
                    la = dt ** P["POT"] / (da ** P["POT"] + dt ** P["POT"] + 1e-12); row = la * ra + (1 - la) * rt
            else:
                d_, row = _perto(R[i], Ts, kdS)
                if row is None: continue
            f = P["PELE_W"] * masc_w[i]; D[i] = (1 - f) * D0[i] + f * row
        return top4(D)
    PQ = [PeleQuadro(pm.pele_posar(Ap)) for rot, est, A, Ap in quadros]
    PQa = [PeleQuadro(q_.S, Ta_) for q_ in PQ]; PQt = [PeleQuadro(q_.S, Tt_) for q_ in PQ]      # pele do braço / pele do tronco em cada quadro
    eh_manga = wbraco > 0.5
    # sinal das normais da pele: a roupa original, no repouso, está quase toda fora
    g0 = mn.Corpo(R0, D0, po).posar(quadros[0][2]); sd0, _, _ = PQ[0].perto(g0[::7]); SINAL = 1.0 if np.median(sd0) > 0 else -1.0
    A4 = [A.reshape(nb, 4, 3)[:, :3, :] for rot, est, A, Ap in quadros]
    manga_c = np.where((cls0 == 1) & livre)[0]

    def medir_e_corrigir(R, D, corrigir=True):
        """-> (correção de repouso por vértice, resumo). Usa todos os quadros."""
        soma = np.zeros((s.nv, 3)); cont = np.zeros(s.nv); res = []
        corpo = mn.Corpo(R, D, po); mm = pm.MalhaArr("x", R, *pesos_wi(D), s.tri, bp, cls0)
        for f, (rot, est, A, Ap) in enumerate(quadros):
            Q = corpo.posar(A); L = np.einsum("ib,bjk->ijk", D[F], A4[f])            # nF × 3 × 3 (linhas)
            cor = np.zeros((s.nv, 3))
            if P["REGRA_BT"] > 0:
                # regra do coordenador (25/11): vértice da MANGA sai na direção da pele do BRAÇO; vértice do TRONCO da peça na
                # direção da pele do TRONCO — nunca "a pele mais perto" (dentro da dobra a mais perto pode ser a do outro lado).
                QF = Q[F]; mg = eh_manga[F]
                alvo_ = np.zeros((len(F), 3)); dist_ = np.zeros(len(F))
                if mg.any(): alvo_[mg], dist_[mg] = PQa[f].alvo(QF[mg], P["FOLGA"])
                if (~mg).any(): alvo_[~mg], dist_[~mg] = PQt[f].alvo(QF[~mg], P["FOLGA"])
                dentro_p = np.abs(tr.voltas(PQ[f].S, pele.tri, QF)) > 0.5
                outra, _ = (PQ[f].alvo(QF, 0.0)); d_qualquer = np.linalg.norm(outra - QF, axis=1)
                viol = dentro_p | (d_qualquer < P["FOLGA"])
                cor[F[viol]] += (alvo_ - QF)[viol]
                n1 = int(dentro_p.sum()); p1 = float(d_qualquer[dentro_p].max()) if n1 else 0.0
                alvo_de = {int(F[k]): alvo_[k] for k in range(len(F))}
            else:
                # C1: pele
                sd, C, N = PQ[f].perto(Q[F]); viol = sd < P["FOLGA"]
                cor[F[viol]] += N[viol] * (P["FOLGA"] - sd[viol])[:, None]
                n1 = int((sd < 0).sum()); p1 = float(-sd.min()) if n1 else 0.0
            # C2: manga × tronco da peça (régua dura)
            n2 = 0; p2 = 0.0
            if f > 0:
                d, _ = pm.dentro_solda(mm, Q, 0.0 if P["DURA"] > 0 else None); n2 = len(d)
                if n2:
                    Tq = Q[mm.T]; kd = cKDTree(Tq.mean(1))
                    for i in d:
                        _, js = kd.query(Q[i], k=12); best = None
                        for j in js:
                            c = tr.ponto_tri(Q[i], *Q[mm.T[j]]); dist = np.linalg.norm(c - Q[i])
                            if best is None or dist < best[0]: best = (dist, j, c)
                        dist, j, c = best; p2 = max(p2, dist); u = (c - Q[i]) / max(dist, 1e-9); passo = dist + P["FOLGA_G"]
                        tv = [v for v in mm.T[j] if livre[v]]
                        if P["REGRA_BT"] > 0:
                            # a manga anda para a pele do braço, o painel atingido para a pele do tronco, cada um a sua parte
                            for v, parte in [(i, P["DIV"] if tv else 1.0)] + [(v, (1 - P["DIV"]) if livre[i] else 1.0) for v in tv]:
                                if not livre[v] or v not in alvo_de: continue
                                m_ = alvo_de[v] - Q[v]; lm = np.linalg.norm(m_)
                                if lm > 1e-6: cor[v] += m_ / lm * min(lm, passo * parte)
                        else:
                            if livre[i]: cor[i] += u * passo * (P["DIV"] if tv else 1.0)
                            for v in tv: cor[v] -= u * passo * ((1 - P["DIV"]) if livre[i] else 1.0)
            res.append((rot, n1, p1, n2, p2))
            if corrigir:
                k = np.linalg.norm(cor[F], axis=1) > 1e-7
                if k.any():
                    if P["MODO_PASSO"] > 0:
                        # sem inversa: direção pela transposta, escala pelo tamanho médio da transformação (não amplifica onde ela achata)
                        Lk = L[k]; esc = np.maximum(np.einsum("ijk,ijk->i", Lk, Lk) / 3.0, 0.3)
                        dr = np.einsum("ij,ikj->ik", cor[F][k], Lk) / esc[:, None]
                    else:
                        dr = np.einsum("ij,ijk->ik", cor[F][k], np.linalg.inv(L[k]))
                    soma[F[k]] += dr; cont[F[k]] += 1
        cr = soma / np.maximum(cont, 1)[:, None]
        return cr, res

    def pesos_wi(D):
        I = np.argsort(-D, axis=1)[:, :4]; W = np.take_along_axis(D, I, 1); return W / W.sum(1, keepdims=True), I

    if P["MODO_PASSO"] > 0:
        R, D = passos(s, R0, P, F, livre, pesos, medir_e_corrigir, x, y, X1, log)
    else:
        R = R0.copy(); D = pesos(R); hist = []
        Lc, Am = s.laplaciano(); Kreg = ((P["L1"] ** 2) * Lc + (P["L2"] ** 4) * (Lc @ sp.diags(1.0 / Am) @ Lc))[F][:, F]
        Tf = np.unique(np.concatenate([[n for n, t in enumerate(s.tri) if livre[t].any()]])); a0 = pm.area3(R0, s.tri[Tf])
        def areas(R): r = pm.area3(R, s.tri[Tf]) / a0; return r.min(), r.max(), int(((r < 0.6) | (r > 1.6)).sum())
        alvo = np.zeros((s.nv, 3)); ativo = np.zeros(s.nv, bool)
        def suavizar():
            c = ativo[F] * Am[F] * P["K"]; M = (sp.diags(c) + Kreg).tocsc(); solve = spl.factorized(M); d = np.zeros((s.nv, 3))
            for k in range(3): d[F, k] = solve(c * alvo[F, k])
            return d
        total = int(P["ITS"]) + int(P["FINAL"]); relaxou = False
        for it in range(total):
            cr, res = medir_e_corrigir(R, D)
            t1 = sum(r[1] for r in res); t2 = sum(r[3] for r in res); hist.append((t1, t2))
            if it % 5 == 0 or it >= total - 3:
                ar = areas(R)
                log(f"volta {it:2d}: roupa×pele dentro {t1} (pior {max(r[2] for r in res)*1000:.1f} mm) | manga×tronco {t2} (pior {max(r[4] for r in res)*1000:.1f} mm) | "
                    f"mexem {int((np.linalg.norm(R - R0, axis=1) > 1e-4).sum())} v, máx {np.linalg.norm(R - R0, axis=1).max()*1000:.1f} mm | área repouso {ar[0]:.2f}–{ar[1]:.2f} (fora {ar[2]})")
            v = np.linalg.norm(cr, axis=1) > 1e-7
            if not v.any() and (relaxou or int(P["RELAX"]) <= 0): break
            if P["SUAVE"] > 0:
                # alvo acumulado (ação integral): quem ainda viola pede mais; quem já foi alvo mantém o que pediu
                base = np.where(ativo[:, None], alvo, R - R0)
                alvo[v] = base[v] + P["GANHO"] * cr[v]; ativo |= v
                d = suavizar()
            else:
                d = (R - R0) + P["PASSO"] * cr
            d[~livre] = 0; R = R0 + d
            if int(P["RELAX"]) > 0 and not relaxou and it >= total - int(P["POS_RELAX"]) - 1:
                # iguala o pano deslizando sobre a superfície; o que foi alvo passa a ser a posição relaxada
                Rr = relaxar(s, R0, R, x, y, X1, int(P["RELAX"]), 0.35, log); Rr[~livre] = R0[~livre]
                alvo = Rr - R0; ativo = livre.copy(); R = Rr; relaxou = True
            if it % 6 == 5 or relaxou: D = pesos(R)
        D = pesos(R); _, res = medir_e_corrigir(R, D, False)
        log("fim: " + " ; ".join(f"{r[0].split('_')[0]} pele {r[1]}/{r[2]*1000:.1f} manga {r[3]}/{r[4]*1000:.1f}" for r in res) + f" | área repouso {areas(R)}")

    s.Dn = D; s.cls0 = cls0; s.masc = masc
    return s, R0, R


def passos(s, R0, P, F, livre, pesos, medir_e_corrigir, x, y, X1, log):
    """Passos pequenos direto no repouso (25/11, ordem do coordenador): por volta, cada vértice anda no máximo PASSO_MM; o
    passo é alisado (os vizinhos acompanham) e o campo total também; depois de cada volta mede-se, na faixa, a área de cada
    triângulo contra o original (A_MIN–A_MAX) e as faces viradas (0). Volta que amassa é desfeita e o passo cai à metade.
    Devolve o melhor estado NÃO amassado (menor soma manga×tronco + roupa×pele)."""
    # área e faces conferidas na FORMA MENINO em repouso (a mesma da medida final), não no repouso do asset
    T = s.tri; Tf = np.array([n for n, t in enumerate(T) if livre[t].any()]); M0 = R0 + mn.campo(R0); a0 = pm.area3(M0, T[Tf]); n0 = pm.nface(M0, T[Tf])
    def malha_ok(R):
        M = R + mn.campo(R); r = pm.area3(M, T[Tf]) / a0; vir = int((np.einsum("ij,ij->i", pm.nface(M, T[Tf]), n0) < 0).sum())
        return (r.min() >= P["A_MIN"] and r.max() <= P["A_MAX"] and vir == 0), float(r.min()), float(r.max()), vir
    def alisar(c, vezes, mu=0.5):
        for _ in range(vezes):
            n_ = c.copy()
            for i in F:
                if len(s.viz[i]): n_[i] = (1 - mu) * c[i] + mu * c[s.viz[i]].mean(0)
            c = n_; c[~livre] = 0
        return c
    R = R0.copy(); D = pesos(R); passo = P["PASSO_MM"] / 1000.0; melhor = None; parado = 0; relaxes = 0
    for it in range(int(P["VOLTAS"])):
        cr, res = medir_e_corrigir(R, D)
        t1 = sum(r[1] for r in res[1:]); t2 = sum(r[3] for r in res); ok, amin, amax, vir = malha_ok(R)
        nota = (t1 + t2, max(r[2] for r in res) + max(r[4] for r in res))
        if melhor is None or nota < melhor[0]: melhor = (nota, R.copy(), D.copy(), it)
        if it % 5 == 0:
            log(f"volta {it:2d}: roupa×pele {t1} v (pior {max(r[2] for r in res)*1000:.1f} mm) | manga×tronco {t2} v (pior {max(r[4] for r in res)*1000:.1f} mm) | "
                f"mexem {int((np.linalg.norm(R - R0, axis=1) > 1e-4).sum())} v, máx {np.linalg.norm(R - R0, axis=1).max()*1000:.1f} mm | área {amin:.2f}–{amax:.2f}, viradas {vir} | passo {passo*1000:.2f} mm")
        nrm = np.linalg.norm(cr, axis=1)
        if not (nrm > 1e-7).any(): log(f"volta {it}: nenhuma restrição violada"); break
        pcur = passo; aceito = False
        while pcur >= 0.0001:
            st = cr * np.minimum(1.0, pcur / np.maximum(nrm, 1e-12))[:, None]      # cada vértice anda no máximo o passo
            st = alisar(st, int(P["ALISA_PASSO"]))                                    # os vizinhos acompanham
            m_ = np.linalg.norm(st, axis=1).max()
            if m_ > pcur: st *= pcur / m_
            d = (R - R0) + st; d = alisar(d, 1, P["MU_T"])
            if P["DMAX"] > 0:                                   # teto de deslocamento por vértice (silhueta nas poses)
                nd_ = np.linalg.norm(d, axis=1); k_ = nd_ > P["DMAX"]; d[k_] *= (P["DMAX"] / nd_[k_])[:, None]
            Rn = R0 + d
            if malha_ok(Rn)[0]: aceito = True; break
            pcur *= 0.5                                                               # amassou: desfaz e tenta com meio passo
        if aceito:
            R = Rn; parado = 0
            if pcur < passo: passo = max(pcur, 0.00025)
            elif passo < P["PASSO_MM"] / 1000.0: passo = min(P["PASSO_MM"] / 1000.0, passo * 1.5)
        else:
            parado += 1
            if relaxes < int(P.get('RELAXES', 4)):
                # sem espaço de área: iguala o pano deslizando sobre a superfície (a forma não muda) e continua
                Rr = relaxar(s, R0, R, x, y, X1, 8, 0.35, lambda *a_: None); Rr[~livre] = R0[~livre]
                if malha_ok(Rr)[0]: R = Rr; relaxes += 1; passo = P["PASSO_MM"] / 2000.0; log(f"volta {it}: sem espaço de área; pano igualado (deslize tangencial) e segue")
                else: log(f"volta {it}: sem espaço de área e o deslize não ajudou; paro"); break
            else: log(f"volta {it}: sem espaço de área pela 5ª vez; paro"); break
        if it % int(P["PESOS_CADA"]) == int(P["PESOS_CADA"]) - 1: D = pesos(R)
    nota, R, D, it = melhor; ok, amin, amax, vir = malha_ok(R)
    _, res = medir_e_corrigir(R, D, False)
    log(f"melhor estado: volta {it}; " + " ; ".join(f"{r[0].split('_')[0]} pele {r[1]}/{r[2]*1000:.1f} manga {r[3]}/{r[4]*1000:.1f}" for r in res) + f" | área {amin:.2f}–{amax:.2f}, viradas {vir}")
    return R, D


if __name__ == "__main__":
    ent, sai = sys.argv[1], sys.argv[2]
    kw = {k: float(os.environ[k]) for k in PADRAO if k in os.environ}
    a = p11_asset.ler_asset(pm.ASSET); z = np.load(ent)
    s, R0, R = calcular(z, a["bp"], **kw)
    d = np.linalg.norm(R - R0, axis=1); pn = np.abs(s.Dn - s.D).max(1) > 1e-4
    print(f"mexeram {int((d > 1e-5).sum())} vértices (máx {d.max()*1000:.1f} mm); peso novo em {int(pn.sum())}; parâmetros {dict(PADRAO, **kw)}")
    np.savez(sai, pos_unity=R, pos_blender=p11_asset.unity_para_blender(R), mexeu=d > 1e-6, D=s.Dn, peso_novo=pn, masc=s.masc)
    zz = {k: z[k] for k in z.files}; zz["pos"] = R[z["solda"]]; prev = sai.replace(".npz", "_previa.npz")
    I = np.argsort(-s.Dn, axis=1)[:, :4]; W = np.take_along_axis(s.Dn, I, 1); W = W / W.sum(1, keepdims=True); zz["W"] = W[z["solda"]]; zz["I"] = I[z["solda"]]
    np.savez(prev, **zz)
    pm.medir(prev, rapido="--completo" not in sys.argv, f_ref=ent)
