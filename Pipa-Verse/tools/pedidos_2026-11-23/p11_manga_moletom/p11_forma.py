# P11 (25/11/2026) — calcula a FORMA nova da axila/barriga da manga (python do sistema; numpy + scipy), a partir dos vetores
# que o Blender exportou (p11_exportar.py) e devolve as posições novas dos vértices do Blender (soldados) num .npz, que o
# Blender aplica ao vivo no Moletom_CORRIGIDO (p11_aplicar.py). Nada é gravado em Assets.
#
# Alvo: a face de baixo da manga (da costura da axila até antes do cotovelo) e o fundo da cava sobem em direção à pele até
#       ficarem a ALVO (10 mm) dela. O resto da faixa livre (lados da manga, painel do tronco logo abaixo da cava) acompanha.
# Campo: mínimos quadrados com suavidade de 1ª e 2ª ordem na superfície (Laplaciano por cotangente, massa por área), preso em
#        zero fora da faixa livre: ombro, parte de cima da manga, cotovelo, punho, gola, barra e o resto do tronco não mexem.
# Poses: depois, nos quadros REAIS do jogo (os .obj do P07), o que ainda entrar no tronco da peça (régua dura: só os vértices
#        da própria costura ficam de fora) ganha alvo mais forte (até PISO da pele) e a conta é refeita; se a manga já está no
#        PISO, quem cede é o painel do tronco debaixo do braço (em direção à pele do tronco, até PISO_T dela).
# Uso: python p11_forma.py <entrada.npz> <saida.npz> [--completo]    (parâmetros por variável de ambiente, ver PADRAO)
import sys, os, numpy as np
import scipy.sparse as sp, scipy.sparse.linalg as spl
from scipy.spatial import cKDTree
AQ = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQ)
import p11_medir as pm
tr = pm.tr; pele = tr.pele
PADRAO = dict(ALVO=0.010, ALVO_CAVA=0.010, PISO=0.006, PISO_T=0.012, X1=0.30, XC0=0.17, XC1=0.21, L1=0.006, L2=0.022, G0=-0.15, G1=0.75,
              CIMA=-0.35, XT0=0.095, YT0=0.84, YT1=1.06, VOLTAS=6, REFORCO=4.0, DADO=1.0, VIZ=1.0, RELAX=40, RELAX_A=0.35, PELE_W=1.0, F_PERTO=0.020, F_LONGE=0.040, FOLGA_POSE=0.002)
BRACO = [8, 10, 9, 22, 20, 21, 12, 13, 14, 17, 15, 16]          # ArmTwist1-3 e ForeArmTwist1-3 (esq. e dir.) na ordem da peça


def rampa(v, a, b): return np.clip((np.asarray(v, float) - a) / (b - a), 0, 1)
def suave(v, a, b): t = rampa(v, a, b); return t * t * (3 - 2 * t)


class Soldada:
    def __init__(s, z, bp):
        solda = z["solda"]; s.nv = int(solda.max()) + 1; s.solda = solda
        s.R = np.zeros((s.nv, 3)); s.R[solda] = z["pos"]
        D = np.zeros((len(z["pos"]), len(bp)))
        for k in range(4): np.add.at(D, (np.arange(len(D)), z["I"][:, k]), z["W"][:, k])
        s.D = np.zeros((s.nv, len(bp))); s.D[solda] = D
        s.tri = solda[z["tri"]]; s.bp = bp
        s.viz = [[] for _ in range(s.nv)]
        for a, b, c in s.tri: s.viz[a] += [b, c]; s.viz[b] += [a, c]; s.viz[c] += [a, b]
        s.viz = [np.unique(v) for v in s.viz]
        s.novo = np.zeros(s.nv, bool); s.novo[solda] = z["orig"] < 0
        I = np.argsort(-s.D, axis=1)[:, :4]; W = np.take_along_axis(s.D, I, 1); s.I = I; s.W = W / W.sum(1, keepdims=True)
    def malha(s, R=None, D=None, cls=None):
        if D is None: W, I = s.W, s.I
        else: I = np.argsort(-D, axis=1)[:, :4]; W = np.take_along_axis(D, I, 1); W = W / W.sum(1, keepdims=True)
        return pm.MalhaArr("soldada", s.R if R is None else R, W, I, s.tri, s.bp, cls)
    def laplaciano(s):
        """Laplaciano por cotangente (L, positivo semidefinido) e massa por vértice (1/3 da área dos triângulos)."""
        R, T = s.R, s.tri; li, co, va = [], [], []; A = np.zeros(s.nv)
        ar = 0.5 * np.linalg.norm(np.cross(R[T[:, 1]] - R[T[:, 0]], R[T[:, 2]] - R[T[:, 0]]), axis=1)
        for k in range(3): np.add.at(A, T[:, k], ar / 3)
        for k in range(3):
            i, j, o = T[:, k], T[:, (k + 1) % 3], T[:, (k + 2) % 3]
            u, v = R[i] - R[o], R[j] - R[o]
            cot = np.einsum("ij,ij->i", u, v) / np.maximum(np.linalg.norm(np.cross(u, v), axis=1), 1e-12)
            w = np.clip(0.5 * cot, 0.02, 5.0)                    # sem pesos negativos (triângulos obtusos)
            li += [i, j, i, j]; co += [j, i, i, j]; va += [-w, -w, w, w]
        L = sp.csr_matrix((np.concatenate(va), (np.concatenate(li), np.concatenate(co))), shape=(s.nv, s.nv))
        return L, np.maximum(A, 1e-9)


def calcular(z, bp, log=print, **kw):
    P = dict(PADRAO); P.update(kw); ALVO, PISO, PISO_T, X1 = P["ALVO"], P["PISO"], P["PISO_T"], P["X1"]
    s = Soldada(z, bp); R0 = s.R.copy(); x = np.abs(R0[:, 0]); y = R0[:, 1]
    m = s.malha(); quadros = pm.quadros(m); po = m.po; wbraco = s.D[:, BRACO].sum(1)
    def radial(i):
        a, b = (po[8], po[21]) if R0[i, 0] < 0 else (po[12], po[16])
        e = (b - a) / np.linalg.norm(b - a); r = R0[i] - a; r = r - e * (r @ e); return r / max(np.linalg.norm(r), 1e-9)
    # pele perto do braço/axila e pele do tronco, no repouso do asset
    ps = (np.abs(pele.R[:, 0]) > 0.09) & (pele.R[:, 1] > 0.85); Ts = pele.tri[ps[pele.tri].all(1)]
    pt = (np.abs(pele.R[:, 0]) < 0.20) & (pele.R[:, 1] > 0.70) & (pele.R[:, 1] < 1.12); Tt = pele.tri[pt[pele.tri].all(1)]
    # costura da axila e vizinhança (3,5 cm)
    c0 = m.cls[m.tri]; cost = np.zeros(s.nv, bool); cost[m.tri[((c0 == 1).any(1) & (c0 == 2).any(1))].ravel()] = True
    perto_cost = cKDTree(R0[cost]).query(R0)[0] < 0.035
    manga = (wbraco > 0.5) & (x >= 0.13) & (x <= X1 + 0.02) & (y > 0.88)
    cand = (manga | (perto_cost & (x >= 0.13))) & (y > 0.90)
    idx = np.where(cand)[0]
    cosb = np.zeros(s.nv); cosb[idx] = [-(radial(i)[1]) for i in idx]      # 1 = bem embaixo do braço, 0 = de lado, -1 = em cima
    g = np.zeros(s.nv); g[idx] = suave(cosb[idx], P["G0"], P["G1"])
    fx = 1 - suave(x, X1 - 0.075, X1)
    q = np.zeros((s.nv, 3)); dd = np.zeros(s.nv)
    q[idx] = tr.mais_perto(pele.R, Ts, R0[idx]); dd[idx] = np.linalg.norm(R0[idx] - q[idx], axis=1)
    alvo = np.zeros((s.nv, 3)); peso = np.zeros(s.nv)
    for i in idx:
        w = fx[i] * g[i]
        al = ALVO + (P["ALVO_CAVA"] - ALVO) * (1 - suave(x[i], P["XC0"], P["XC1"]))        # junto à costura a folga pedida pode ser maior
        if w <= 0 or dd[i] <= al: continue
        alvo[i] = (q[i] - R0[i]) / dd[i] * (dd[i] - al) * min(1.0, w * 1.5); peso[i] = w * P["DADO"]
    cimaf = cand & (cosb < P["CIMA"])                                        # a parte de cima da manga fica presa
    painel = (wbraco < 0.5) & (x >= P["XT0"]) & (x <= 0.24) & (y >= P["YT0"]) & (y <= P["YT1"])
    livre = ((manga & ~cimaf) | ((x >= P["XT0"]) & (x <= 0.24) & (y >= P["YT0"]) & (y <= P["YT1"]))) & (x <= X1 + 0.02)
    F = np.where(livre)[0]
    L, A = s.laplaciano(); K = (P["L1"] ** 2) * L + (P["L2"] ** 4) * (L @ sp.diags(1.0 / A) @ L); K = K[F][:, F]

    def resolver(alvo, peso):
        M = (sp.diags(peso[F] * A[F]) + K).tocsc(); solve = spl.factorized(M); campo = np.zeros((s.nv, 3))
        for k in range(3): campo[F, k] = solve(peso[F] * A[F] * alvo[F, k])
        return campo

    def guardar_pele(R):
        """Nada da peça entra na pele no repouso: quem mexeu fica a pelo menos PISO (manga) / PISO_T (painel) da pele."""
        R = R.copy(); mex = np.linalg.norm(R - R0, axis=1) > 1e-6
        for sel, T_, piso in ((mex & painel, Tt, PISO_T), (mex & ~painel, Ts, PISO)):
            ii = np.where(sel)[0]
            if not len(ii): continue
            qq = tr.mais_perto(pele.R, T_, R[ii]); d2 = np.linalg.norm(R[ii] - qq, axis=1); w = np.abs(tr.voltas(pele.R, pele.tri, R[ii])) > 0.5
            d0 = np.linalg.norm(R0[ii] - tr.mais_perto(pele.R, T_, R0[ii]), axis=1)
            for n, i in enumerate(ii):
                lim = min(piso, d0[n])                       # nunca exige mais folga do que o original já tinha
                if w[n]: R[i] = qq[n] + (qq[n] - R[i]) / max(d2[n], 1e-9) * lim
                elif d2[n] < lim: R[i] = qq[n] + (R[i] - qq[n]) / max(d2[n], 1e-9) * lim
        return R

    # ---- pesos: a parte que fica justa passa a seguir a PELE (senão a pele da axila, que dobra com outros pesos, fura a roupa)
    idxp = {k: i for i, k in enumerate(m.chave)}; mapa = np.array([idxp.get(k, -1) for k in pele.chave])
    cenS = pele.R[Ts].mean(1); kdS = cKDTree(cenS); cls0 = m.cls.copy(); D0 = s.D.copy()
    forca_pele = np.zeros(s.nv)                                   # vértice que furou a pele numa pose passa a seguir a pele por inteiro
    def pesos(R):
        """D novo (nv x ossos): mistura dos pesos originais com os da pele no ponto mais perto, conforme a folga e o deslocamento."""
        D = D0.copy(); desl = np.linalg.norm(R - R0, axis=1)
        if P["PELE_W"] <= 0: return D
        for i in np.where(desl > 0.001)[0]:
            _, js = kdS.query(R[i], k=24); melhor = None
            for j in js:
                c = tr.ponto_tri(R[i], *pele.R[Ts[j]]); dist = np.linalg.norm(c - R[i])
                if melhor is None or dist < melhor[0]: melhor = (dist, j, c)
            dist, j, c = melhor
            f = max(P["PELE_W"] * (1 - suave(dist, P["F_PERTO"], P["F_LONGE"])) * suave(desl[i], 0.001, 0.006), forca_pele[i])
            if f <= 0: continue
            ta, tb, tc = pele.R[Ts[j]]; v0, v1, v2 = tb - ta, tc - ta, c - ta
            d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1; den = d00 * d11 - d01 * d01
            bv = (d11 * d20 - d01 * d21) / den; bw = (d00 * d21 - d01 * d20) / den; bar = (1 - bv - bw, bv, bw)
            row = np.zeros(m.nb); okp = True
            for k in range(3):
                for b_ in np.where(pele.D[Ts[j][k]] > 0)[0]:
                    if mapa[b_] < 0: okp = False; break
                    row[mapa[b_]] += bar[k] * pele.D[Ts[j][k], b_]
            if not okp or row.sum() <= 0: continue
            mix = (1 - f) * D0[i] + f * row / row.sum(); top = np.argsort(mix)[::-1][:4]; nova = np.zeros(m.nb); nova[top] = mix[top]; D[i] = nova / nova.sum()
        return D

    def estado():
        R = guardar_pele(R0 + resolver(alvo, peso))
        if int(P["RELAX"]) > 0: R = relaxar(s, R0, R, x, y, X1, int(P["RELAX"]), P["RELAX_A"], lambda *a_: None)
        return R, pesos(R)

    R, D = estado()
    f0 = np.linalg.norm(alvo - (R - R0), axis=1)[peso > 0.8]
    log(f"alvo: {int((peso > 0).sum())} v ({int((peso > 0.8).sum())} na barriga); mexem {int((np.linalg.norm(R - R0, axis=1) > 1e-4).sum())} v; "
        f"subida máx {np.linalg.norm(R - R0, axis=1).max()*1000:.1f} mm; falta para o alvo na barriga: mediana {np.median(f0)*1000:.1f} mm, máx {f0.max()*1000:.1f} mm")
    zona = (x > 0.11) & (x < 0.34) & (y > 0.84); m_orig = s.malha(R0, D0, cls0)
    # pele: o que o ORIGINAL já tem dentro da pele em cada quadro (para comparar: a correção não pode piorar)
    base_pele = {}
    for rot, est, Aq, Ap in quadros:
        S = pele.posar(Ap); base_pele[rot] = np.abs(tr.voltas(S, pele.tri, m_orig.posar(Aq)[zona])) > 0.5
    for volta in range(int(P["VOLTAS"])):
        mm = s.malha(R, D, cls0); tot = 0; pior = 0.0; pm_ = 0; pt_ = 0; pp_ = 0; totp = 0
        mex = np.linalg.norm(R - R0, axis=1) > 0.001
        for rot, est, Aq, Ap in quadros[1:]:
            Q = mm.posar(Aq); d, p = pm.dentro_solda(mm, Q, 0.0); tot += len(d); pior = max(pior, p)
            # roupa x pele: vértice mexido que está dentro da pele posada e que no original não estava
            S = pele.posar(Ap); iz = np.where(zona & mex)[0]; wz = np.abs(tr.voltas(S, pele.tri, Q[iz])) > 0.5
            bz = np.zeros(s.nv, bool); bz[np.where(zona)[0]] = base_pele[rot]
            for i in iz[wz]:
                if bz[i]: continue
                totp += 1
                if forca_pele[i] < 1: forca_pele[i] = 1.0; pp_ += 1
                elif np.linalg.norm(alvo[i]) > 0.002: alvo[i] *= max(0.0, 1 - 0.004 / np.linalg.norm(alvo[i])); peso[i] = max(peso[i], P["REFORCO"]); pp_ += 1
            if not len(d): continue
            cen = Q[mm.T].mean(1); kd = cKDTree(cen)
            for i in d:
                folga = np.linalg.norm(R[i] - q[i]) if dd[i] > 0 else 0.0
                if cand[i] and folga > PISO + 0.0015:
                    novo = (q[i] - R0[i]) / dd[i] * (dd[i] - PISO)
                    alvo[i] = novo; peso[i] = min(1e4, max(P["REFORCO"], peso[i] * 3.0)); pm_ += 1      # a cada volta o reforço cresce
                    if P["VIZ"] > 0:                         # os vizinhos sobem junto (sem isso o reforço faz um bico)
                        for j in s.viz[i]:
                            if not cand[j] or dd[j] <= PISO: continue
                            nj = (q[j] - R0[j]) / dd[j] * (dd[j] - PISO)
                            if np.linalg.norm(nj) > np.linalg.norm(alvo[j]): alvo[j] = nj
                            peso[j] = min(1e4, max(peso[j], peso[i] * P["VIZ"]))
                else:
                    _, js = kd.query(Q[i], k=12); melhor = None
                    for j in js:
                        c = tr.ponto_tri(Q[i], *Q[mm.T[j]]); dist = np.linalg.norm(c - Q[i])
                        if melhor is None or dist < melhor[0]: melhor = (dist, j)
                    for v in mm.T[melhor[1]]:
                        if not painel[v] or not livre[v]: continue
                        qv = tr.mais_perto(pele.R, Tt, R0[v:v + 1])[0]; dv = np.linalg.norm(R0[v] - qv)
                        anda = min(max(0.0, dv - PISO_T), np.linalg.norm(alvo[v]) + melhor[0] + 0.004)
                        if anda > np.linalg.norm(alvo[v]): alvo[v] = (qv - R0[v]) / dv * anda; peso[v] = max(peso[v], P["REFORCO"]); pt_ += 1
        log(f"poses, volta {volta}: manga×tronco {tot} v dentro (soma dos 6 quadros, régua dura), pior {pior*1000:.1f} mm; roupa×pele a mais que o original {totp} v; "
            f"reforço: manga {pm_} v, painel {pt_} v, pele {pp_} v")
        if (tot == 0 and totp == 0) or (pm_ == 0 and pt_ == 0 and pp_ == 0): break
        R, D = estado()
    s.Dn = D; s.cls0 = cls0
    log(f"pesos: {int((np.abs(s.Dn - D0).max(1) > 1e-4).sum())} vértices com peso novo")
    return s, R0, R


def relaxar(s, R0, R, x, y, X1, its, alfa, log):
    """Iguala o pano: os vértices deslizam SOBRE a superfície nova (a forma não muda) para a razão de área de cada triângulo
    (novo/original) ficar parecida com a dos vizinhos — sem isso a barriga da manga fica com triângulos encolhidos e a cava
    com triângulos esticados. Região que pode deslizar: a manga inteira em volta do braço, da costura até antes do cotovelo, e
    o tronco em volta da cava; o resto fica preso. Cada vértice é reprojetado na superfície de antes do relaxamento."""
    T = s.tri; a0 = pm.area3(R0, T); forma = R.copy()
    E = (((x >= 0.125) & (x <= X1 + 0.02) & (y > 0.88)) | ((x >= 0.085) & (x <= 0.24) & (y >= 0.82) & (y <= 1.10)))
    # bordas da peça e vértices de fora de E ficam presos
    from collections import Counter
    ce = Counter()
    for t in T:
        for k in range(3): ce[tuple(sorted((t[k], t[(k + 1) % 3])))] += 1
    borda = np.zeros(s.nv, bool)
    for (i, j), n in ce.items():
        if n == 1: borda[i] = borda[j] = True
    E &= ~borda; idx = np.where(E)[0]
    tris_de = [[] for _ in range(s.nv)]
    for n, t in enumerate(T):
        for v in t: tris_de[v].append(n)
    Tf = np.unique(np.concatenate([tris_de[i] for i in idx])); Tforma = T[Tf]
    r_ini = pm.area3(R, T)[Tf] / a0[Tf]
    for it in range(its):
        ar = pm.area3(R, T); r = ar / a0; cen = R[T].mean(1); vn = tr.normais(R, T); novo = R.copy()
        for i in idx:
            ts = tris_de[i]; rm = r[ts].mean(); w = (r[ts] - rm) / max(rm, 1e-9)
            mov = (w[:, None] * (cen[ts] - R[i])).sum(0) / len(ts) * 3.0
            mov -= vn[i] * (mov @ vn[i]); novo[i] = R[i] + alfa * mov
        novo[idx] = tr.mais_perto(forma, Tforma, novo[idx]); R = novo
    r_fim = pm.area3(R, T)[Tf] / a0[Tf]
    log(f"relaxamento ({its} voltas): razão de área na região {r_ini.min():.2f}–{r_ini.max():.2f} -> {r_fim.min():.2f}–{r_fim.max():.2f}; "
        f"fora de 0,6–1,6: {int(((r_ini < 0.6) | (r_ini > 1.6)).sum())} -> {int(((r_fim < 0.6) | (r_fim > 1.6)).sum())}; deslize máx {np.linalg.norm(R - forma, axis=1).max()*1000:.1f} mm")
    return R


if __name__ == "__main__":
    import p11_asset
    ent, sai = sys.argv[1], sys.argv[2]
    kw = {k: float(os.environ[k]) for k in PADRAO if k in os.environ}
    a = p11_asset.ler_asset(pm.ASSET); z = np.load(ent)
    s, R0, R = calcular(z, a["bp"], **kw)
    d = np.linalg.norm(R - R0, axis=1)
    print(f"mexeram {int((d > 1e-5).sum())} vértices soldados; máx {d.max()*1000:.1f} mm; parâmetros {dict(PADRAO, **kw)}")
    np.savez(sai, pos_unity=R, pos_blender=p11_asset.unity_para_blender(R), mexeu=d > 1e-6, D=s.Dn, peso_novo=np.abs(s.Dn - s.D).max(1) > 1e-4)
    zz = {k: z[k] for k in z.files}; zz["pos"] = R[z["solda"]]; prev = sai.replace(".npz", "_previa.npz")
    I = np.argsort(-s.Dn, axis=1)[:, :4]; W = np.take_along_axis(s.Dn, I, 1); W = W / W.sum(1, keepdims=True); zz["W"] = W[z["solda"]]; zz["I"] = I[z["solda"]]
    np.savez(prev, **zz)
    pm.medir(prev, rapido="--completo" not in sys.argv)
