# P11 (25/11/2026) — RECORTE do moletom rec7sgn6 (outro corte, para o Eduardo aprovar o visual). Python do sistema; nada em Assets.
#   python p11_recorte.py corpo                      limite do CORPO: vão entre a pele do braço e a pele do tronco, sem roupa, em todos os quadros
#   python p11_recorte.py criar <saida.npz> [k=v..]  calcula uma versão do recorte a partir de medidas/blender_original.npz (sem os loops)
#   python p11_recorte.py medir <previa.npz> <i> <n> mede a versão nos quadros i de n (para rodar em paralelo); resumo: p11_recorte.py resumo <prefixo>
# Recorte: (a) manga mais estreita do meio do braço ao punho, em volta toda, e a barriga da manga desde a cava: folga CS sobre a pele do braço;
#          (b) lateral do tronco mais justa da cava até antes da barra: folga CT sobre a pele do tronco; a cava sobe junto (as duas regras se encontram);
#          capuz, gola, bolso (frente), barra e punho não mexem; mesma malha (sem vértices novos), mesmos UVs.
# Pesos: só onde a forma mudou, pela transição braço/tronco das duas peles (quem fica rente ao braço anda com o braço, rente ao tronco com o tronco).
import sys, os, numpy as np
from scipy.spatial import cKDTree
AQ = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQ)
import p11_pose2 as p2
pp = p2.pp; pm = pp.pm; tr = pm.tr; mn = pp.mn; m0 = pp.m0; pele = pp.pele
from p11_forma import Soldada, suave, BRACO
PADRAO = dict(CS=0.008, CT=0.008, PISO=0.006, XM0=0.20, XM1=0.24, XP0=0.425, XP1=0.455, YB0=0.70, YB1=0.75, YC=1.03, AZ0=40.0, AZ1=62.0, ALISA=4, RELAX=40, FP0=0.002, FP1=0.010, POT=2.0, CAVA=0.008, COST=0.0, PESO_TRONCO=0.0, PESO_MASC=0.0)
MED = os.path.join(AQ, "medidas")


# ------------------------------------------------------------------------------------------------ quadros de todas as poses
def todos_quadros():
    """[(rótulo, grupo, ossos da peça, ossos da pele)]: os 8 quadros de pipa do P07 sem abrir (+0°, jogador), +4° e +14° (NPCs), e todos
    os quadros de andar, idle e sentado (idle_peso, pipa_parado e puxar_linha crus são idênticos ao idle)."""
    os.environ.pop("P11_ABRIR", None); pm._QUADROS = None; out = []; npl = p2.nomes_pele
    for rot, est, A, Ap in pm.quadros()[1:]:
        for g in (0, 4, 14):
            out.append((f"{rot}+{g}", f"pipa +{g}°", pp.abrir(A, g, pp.NOMES, p2.PG, p2.bracos(pp.NOMES, "Left")), pp.abrir(Ap, g, npl, p2.PS, p2.bracos(npl, "Left"))))
    for c in ("andar", "idle", "sentado"):
        for k, Ag, As in p2.quadros_do(c): out.append((f"{c}#{k[1]}", c, Ag, As))
    # os mesmos clipes com os DOIS braços abertos até o CORPO (sem roupa) deixar caber dois panos (vão >= 16 mm; medidas/recorte/corpo_graus.txt)
    for c, g in (("andar", 30), ("idle", 20), ("sentado", 30)):
        for k, Ag, As in p2.quadros_do(c):
            for lado in ("Left", "Right"): Ag = p2.abrir_lado(Ag, g, pp.NOMES, p2.PG, lado); As = p2.abrir_lado(As, g, npl, p2.PS, lado)
            out.append((f"{c}+{g}#{k[1]}", f"{c} +{g}° (braços abertos)", Ag, As))
    return out


def peles():
    domS = np.argmax(pele.D, 1); braS = np.abs(pele.po[domS][:, 0]) > 0.12
    Ta = pele.tri[braS[pele.tri].all(1)]; Tt = pele.tri[(~braS)[pele.tri].all(1)]
    return braS, Ta, Tt


def corpo():
    braS, Ta, Tt = peles(); Q = todos_quadros(); res = {}
    vb = np.where(braS & (np.abs(pele.R[:, 0]) > 0.17))[0]             # pele do braço, do meio do braço para baixo (fora da dobra da axila)
    for rot, grp, Ag, As in Q:
        if grp in ("pipa +4°",): continue
        S = pp.S.posar(As); w = np.abs(tr.voltas(S, Tt, S[vb])) > 0.5      # (superfície aberta do tronco: só indicativo)
        kd = cKDTree(S[np.unique(Tt)]); d = kd.query(S[vb])[0]
        r = res.setdefault(grp, [1e9, 0, 0, None]); r[1] += 1
        if d.min() < r[0]: r[0] = float(d.min()); r[3] = rot
        r[2] += int((d < 0.012).sum() > 0)
    print("## limite do CORPO (sem roupa): menor distância entre a pele do braço (do meio do braço ao punho/mão) e a pele do tronco/quadril/coxa")
    print("| grupo | quadros | menor vão (mm) | quadro | quadros com vão < 12 mm (não cabem 2 panos a 6 mm) |"); print("|---|---|---|---|---|")
    for g, (dmin, n, nb, rot) in res.items(): print(f"| {g} | {n} | {dmin*1000:.1f} | {rot} | {nb} |")


# ------------------------------------------------------------------------------------------------ criar o recorte
def relaxar_m(s, R0, R, E, its, alfa=0.35):
    """Iguala o pano na região E: os vértices deslizam sobre a superfície nova (a forma não muda)."""
    T = s.tri; a0 = pm.area3(R0, T); forma = R.copy(); idx = np.where(E)[0]
    tris_de = [[] for _ in range(s.nv)]
    for n, t in enumerate(T):
        for v in t: tris_de[v].append(n)
    Tf = np.unique(np.concatenate([tris_de[i] for i in idx])); Tforma = T[Tf]
    for it in range(its):
        ar = pm.area3(R, T); r = ar / a0; cen = R[T].mean(1); vn = tr.normais(R, T); novo = R.copy()
        for i in idx:
            ts = tris_de[i]; rm = r[ts].mean(); w = (r[ts] - rm) / max(rm, 1e-9)
            mov = (w[:, None] * (cen[ts] - R[i])).sum(0) / len(ts) * 3.0; mov -= vn[i] * (mov @ vn[i]); novo[i] = R[i] + alfa * mov
        novo[idx] = tr.mais_perto(forma, Tforma, novo[idx]); R = novo
    return R


def criar(saida, **kw):
    P = dict(PADRAO); P.update(kw); z = np.load(os.path.join(MED, "blender_original.npz")); s = Soldada(z, pp.a["bp"]); R0 = s.R.copy(); D0 = s.D.copy()
    x = np.abs(R0[:, 0]); y = R0[:, 1]; zc = R0[:, 2]; wbraco = D0[:, BRACO].sum(1); braS, Ta, Tt = peles(); po = m0.po
    def radial(i):
        a, b = (po[8], po[21]) if R0[i, 0] < 0 else (po[12], po[16])
        e = (b - a) / np.linalg.norm(b - a); r = R0[i] - a; r = r - e * (r @ e); return r / max(np.linalg.norm(r), 1e-9)
    cosb = np.array([-(radial(i)[1]) for i in range(s.nv)])
    # bordas (gola, punho, barra, capuz) presas
    from collections import Counter
    ce = Counter()
    for t in s.tri:
        for k in range(3): ce[tuple(sorted((t[k], t[(k + 1) % 3])))] += 1
    borda = np.zeros(s.nv, bool)
    for (i, j), n in ce.items():
        if n == 1: borda[i] = borda[j] = True
    # (a) manga: em volta toda do meio do braço ao punho; só a barriga (face de baixo) entre a cava e o meio do braço
    volta = suave(x, P["XM0"], P["XM1"]) * (1 - suave(x, P["XP0"], P["XP1"]))
    barriga = suave(x, 0.14, 0.16) * (1 - suave(x, P["XM0"], P["XM1"])) * suave(cosb, -0.15, 0.5)
    m_manga = (wbraco > 0.5) * np.maximum(volta, barriga) * (y > 0.85)
    # (b) lateral do tronco: pelos lados (azimute em volta do eixo do tronco), da cava até antes da barra
    z0 = float(np.median(zc[(wbraco < 0.5) & (y > 0.75) & (y < 0.95)])); az = np.degrees(np.arctan2(x, np.abs(zc - z0) + 1e-9))
    m_tronco = (wbraco <= 0.5) * suave(az, P["AZ0"], P["AZ1"]) * suave(y, P["YB0"], P["YB1"]) * (1 - suave(y, P["YC"], P["YC"] + 0.04)) * suave(x, 0.07, 0.10)
    masc = np.maximum(m_manga, m_tronco); masc[borda] = 0
    if P["COST"] > 0:
        # a costura da cava (metade de baixo) fica onde está e o recorte cresce a partir dela: sem isso o pano da cava é comprimido (< 0,6)
        mm_ = s.malha(); c0 = mm_.cls[mm_.tri]; cost = np.zeros(s.nv, bool); cost[mm_.tri[((c0 == 1).any(1) & (c0 == 2).any(1))].ravel()] = True
        cb = cost & (y < 1.06)
        if cb.any(): masc *= suave(cKDTree(R0[cb]).query(R0)[0], 0.004, P["COST"])
    for _ in range(2):
        n_ = masc.copy()
        for i in range(s.nv):
            if len(s.viz[i]): n_[i] = 0.5 * masc[i] + 0.5 * masc[s.viz[i]].mean()
        masc = n_ * (masc > 0); masc[borda] = 0
    F = np.where(masc > 0.02)[0]; eh_manga = wbraco > 0.5
    # alvo: ponto mais perto da pele certa (braço para a manga, tronco para a lateral) + folga
    alvo = R0.copy()
    for sel, T_, folga in ((eh_manga, Ta, P["CS"]), (~eh_manga, Tt, P["CT"])):
        ii = F[sel[F]]
        if not len(ii): continue
        q = tr.mais_perto(pele.R, T_, R0[ii]); d = np.linalg.norm(R0[ii] - q, axis=1)
        for n, i in enumerate(ii):
            # junto à cava a folga pedida é CAVA (a cava sobe só um pouco): manga entre a costura e o meio do braço; tronco logo abaixo da cava
            pc = (1 - suave(x[i], 0.15, P["XM1"])) if sel[i] and eh_manga[i] else suave(y[i], 0.93, 1.0)
            fo = folga + (P["CAVA"] - folga) * pc
            if d[n] > fo: alvo[i] = q[n] + (R0[i] - q[n]) / d[n] * fo
    d = (alvo - R0) * masc[:, None]
    for _ in range(int(P["ALISA"])):                                   # campo liso (sem bico)
        n_ = d.copy()
        for i in F:
            if len(s.viz[i]): n_[i] = 0.5 * d[i] + 0.5 * d[s.viz[i]].mean(0)
        d = n_; d[masc <= 0.02] = 0
    R = R0 + d
    def piso(R):
        """Nada a menos de PISO da pele (nem dentro), no repouso: empurra para fora pela pele mais perto."""
        R = R.copy(); q = tr.mais_perto(pele.R, pele.tri, R[F]); dd = np.linalg.norm(R[F] - q, axis=1); w = np.abs(tr.voltas(pele.R, pele.tri, R[F])) > 0.5
        d0 = np.linalg.norm(R0[F] - tr.mais_perto(pele.R, pele.tri, R0[F]), axis=1)
        for n, i in enumerate(F):
            lim = min(P["PISO"], d0[n])
            if w[n]: R[i] = q[n] + (q[n] - R[i]) / max(dd[n], 1e-9) * lim
            elif dd[n] < lim: R[i] = q[n] + (R[i] - q[n]) / max(dd[n], 1e-9) * lim
        return R
    R = piso(R)
    if int(P["RELAX"]) > 0:
        E = ((masc > 0) | ((wbraco > 0.5) & (x > 0.13) & (x < P["XP1"])) | ((wbraco <= 0.5) & (y > P["YB0"]) & (y < 1.10) & (x > 0.03))) & ~borda
        R = relaxar_m(s, R0, R, E, int(P["RELAX"])); R = piso(R)
    # garantia da malha: onde algum triângulo passou de 0,62–1,55 (forma menino) ou virou, o recorte recua um pouco ali, até não sobrar nenhum
    M0_ = R0 + mn.campo(R0); a0_ = pm.area3(M0_, s.tri); n0_ = pm.nface(M0_, s.tri)
    for volta_ in range(80):
        M1_ = R + mn.campo(R); r_ = pm.area3(M1_, s.tri) / a0_; ruim = (r_ < 0.62) | (r_ > 1.55) | (np.einsum("ij,ij->i", pm.nface(M1_, s.tri), n0_) < 0)
        if not ruim.any(): break
        vs = np.unique(s.tri[ruim]); viz_ = np.unique(np.concatenate([s.viz[v] for v in vs])); f_ = np.ones(s.nv); f_[viz_] = 0.96; f_[vs] = 0.90
        R = R0 + (R - R0) * f_[:, None]
    print(f"garantia da malha: {volta_} voltas de recuo local")
    # pesos: só onde a forma mudou, pela transição braço/tronco das duas peles
    par = pm.quadros.par if hasattr(pm.quadros, "par") else None
    if par is None: pm.quadros(); par = pm.quadros.par
    if P["PESO_MASC"] > 0:
        # v3: a fonte dos pesos da manga é só a pele do braço até o punho (sem a mão): perto do punho a mão puxava a manga
        vb_ = np.abs(pele.R[:, 0]) < 0.47; Ta = Ta[vb_[Ta].all(1)]
    kdA = cKDTree(pele.R[Ta].mean(1)); kdT = cKDTree(pele.R[Tt].mean(1)); nb = m0.nb
    def perto(p, T_, kd):
        _, js = kd.query(p, k=16); best = None
        for j in js:
            c = tr.ponto_tri(p, *pele.R[T_[j]]); dd = np.linalg.norm(c - p)
            if best is None or dd < best[0]: best = (dd, j, c)
        dd, j, c = best; ta, tb, tc = pele.R[T_[j]]; v0, v1, v2 = tb - ta, tc - ta, c - ta
        d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1; den = d00 * d11 - d01 * d01
        bv = (d11 * d20 - d01 * d21) / den; bw = (d00 * d21 - d01 * d20) / den; bar = (1 - bv - bw, bv, bw); row = np.zeros(nb)
        for k in range(3):
            for b_ in np.where(pele.D[T_[j][k]] > 0)[0]:
                if par[b_] >= 0 and not (P["PESO_MASC"] > 0 and "Hand" in pp.NOMES[par[b_]]): row[par[b_]] += bar[k] * pele.D[T_[j][k], b_]
        return dd, (row / row.sum() if row.sum() > 0.5 else None)
    D = D0.copy(); desl = np.linalg.norm(R - R0, axis=1)
    for i in np.where(desl > P["FP0"])[0]:
        da, ra = perto(R[i], Ta, kdA); dt, rt = perto(R[i], Tt, kdT)
        if ra is None and rt is None: continue
        if P["PESO_TRONCO"] <= 0:
            # v2: só a MANGA muda de peso (segue a pele do braço); a lateral do tronco fica com os pesos originais (na v1 ela pegou ossos da coxa perto da barra)
            if not eh_manga[i] or ra is None: continue
            row = ra
        else:
            row = rt if ra is None else ra if rt is None else (dt ** P["POT"] * ra + da ** P["POT"] * rt) / (da ** P["POT"] + dt ** P["POT"] + 1e-12)
        f = suave(desl[i], P["FP0"], P["FP1"])
        if P["PESO_MASC"] > 0: f *= suave(masc[i], 0.3, 0.8)      # v3: peso novo só onde o recorte atua de fato (não em quem só deslizou no relaxamento)
        if f <= 0: continue
        mix = (1 - f) * D0[i] + f * row; top = np.argsort(mix)[::-1][:4]; nova = np.zeros(nb); nova[top] = mix[top]; D[i] = nova / nova.sum()
    # relato do repouso (forma menino)
    M0 = R0 + mn.campo(R0); M1 = R + mn.campo(R); mex = desl > 1e-6; tm = mex[s.tri].any(1)
    r = pm.area3(M1, s.tri)[tm] / pm.area3(M0, s.tri)[tm]; vir = int((np.einsum("ij,ij->i", pm.nface(M1, s.tri), pm.nface(M0, s.tri)) < 0)[tm].sum())
    qf = tr.mais_perto(pele.R, pele.tri, R[F]); folga = np.linalg.norm(R[F] - qf, axis=1); f0 = np.linalg.norm(R0[F] - tr.mais_perto(pele.R, pele.tri, R0[F]), axis=1)
    print(f"recorte: {int(mex.sum())} vértices mexem (máx {desl.max()*1000:.1f} mm, mediana dos que mexem {np.median(desl[mex])*1000:.1f} mm); peso novo em {int((np.abs(D - D0).max(1) > 1e-4).sum())}")
    print(f"repouso (forma menino): área {r.min():.2f}–{r.max():.2f}, fora de 0,6–1,6: {int(((r < 0.6) | (r > 1.6)).sum())} de {int(tm.sum())}, faces viradas {vir}")
    print(f"folga à pele na faixa: antes mediana {np.median(f0)*1000:.0f} mm (máx {f0.max()*1000:.0f}) -> depois mediana {np.median(folga)*1000:.0f} mm (mín {folga.min()*1000:.1f}, máx {folga.max()*1000:.0f})")
    I = np.argsort(-D, axis=1)[:, :4]; W = np.take_along_axis(D, I, 1); W = W / W.sum(1, keepdims=True)
    np.savez(saida, pos_unity=R, pos_blender=pp.p11_asset.unity_para_blender(R), mexeu=desl > 1e-6, D=D, peso_novo=np.abs(D - D0).max(1) > 1e-4, masc=masc)
    zz = {k: z[k] for k in z.files}; zz["pos"] = R[z["solda"]]; zz["W"] = W[z["solda"]]; zz["I"] = I[z["solda"]]; np.savez(saida.replace(".npz", "_previa.npz"), **zz)


# ------------------------------------------------------------------------------------------------ medir em todos os quadros
def medir(previa, i, n):
    m1 = p2.carregar("recorte", previa); Q = todos_quadros()[i::n]
    mx = (np.linalg.norm(m1.R - m0.R, axis=1) > 1e-6) | (np.abs(m1.D - m0.D).max(1) > 1e-4); tm = mx[m0.tri].any(1); rep = pm.area3(m0.R, m0.tri)
    import scipy.ndimage as ndi
    for rot, grp, Ag, As in Q:
        Q0 = m0.posar(Ag); Q1 = m1.posar(Ag); S = pp.S.posar(As); exato = not grp.startswith("pipa")
        # roupa × pele medida na MANGA + AXILA + LATERAL (acima da barra e fora da gola): é onde o recorte mexe. A barra sobre as coxas (sentado) e a
        # gola são outra coisa e ficam na coluna "resto"; nos quadros de pipa a pele de mãos/pernas não tem osso exato (fica fora).
        cima = ((np.abs(m0.R[:, 0]) > 0.09) & (m0.R[:, 1] > 0.80) & (m0.R[:, 1] < 1.08)) | (np.abs(m0.R[:, 0]) > 0.20)
        zona = cima & (np.abs(m0.R[:, 0]) < 0.44)
        resto0 = resto1 = -1
        if exato:
            ir = np.where(~zona)[0]; resto0 = int((np.abs(tr.voltas(S, pele.tri, Q0[ir])) > 0.5).sum()); resto1 = int((np.abs(tr.voltas(S, pele.tri, Q1[ir])) > 0.5).sum())
        d0, p0 = pm.dentro_solda(m0, Q0); d1, p1 = pm.dentro_solda(m1, Q1); iz = np.where(zona)[0]
        w0 = np.abs(tr.voltas(S, pele.tri, Q0[iz])) > 0.5; w1 = np.abs(tr.voltas(S, pele.tri, Q1[iz])) > 0.5
        # folga < 2 mm (fora da pele mas rente): só perto da pele
        kd = cKDTree(S); dv = kd.query(Q1[iz])[0]; perto = iz[(dv < 0.012) & ~w1]; rente = 0
        if len(perto):
            qq = tr.mais_perto(S, pele.tri, Q1[perto]); rente = int((np.linalg.norm(Q1[perto] - qq, axis=1) < 0.002).sum())
        ar_ = pm.area3(Q0, m0.tri); s0 = ar_ / rep; usa = tm & (s0 >= 0.5) & (s0 <= 2.0); r = (pm.area3(Q1, m0.tri) / np.maximum(ar_, 1e-15))[usa]
        vir = int((np.einsum("ij,ij->i", pm.nface(Q1, m0.tri), pm.nface(Q0, m0.tri)) < 0)[usa].sum())
        V, fr = tr.vistas(m0, Q0); sil = {}
        for nome, d in V.items():
            a_ = np.cross(d, [0, 1, 0]) if abs(d[1]) < 0.9 else np.cross(d, fr); a_ /= np.linalg.norm(a_); b_ = np.cross(d, a_)
            allQ = np.vstack([Q0, Q1]); ox, oy = (allQ @ a_).min() - 0.002, (allQ @ b_).min() - 0.002
            shape = (int(((allQ @ b_).max() - oy) / 0.001) + 4, int(((allQ @ a_).max() - ox) / 0.001) + 4)
            c0 = tr.contorno(ndi.binary_fill_holes(pm.mascara(Q0, m0.tri, a_, b_, ox, oy, shape))); c1 = tr.contorno(ndi.binary_fill_holes(pm.mascara(Q1, m0.tri, a_, b_, ox, oy, shape)))
            sil[nome] = float(max(cKDTree(c1).query(c0)[0].max(), cKDTree(c0).query(c1)[0].max()))
        print("Q|" + "|".join(str(v) for v in (rot, grp, len(d0), round(p0 * 1000, 1), len(d1), round(p1 * 1000, 1), int(w0.sum()), int(w1.sum()), rente,
              round(float(r.min()), 2), round(float(r.max()), 2), int(((r < 0.6) | (r > 1.6)).sum()), vir, *[round(sil[k], 1) for k in ("frente", "trás", "esquerda", "direita", "de baixo", "de cima")],
              ",".join(str(v) for v in d1[:12]), ",".join(str(v) for v in iz[w1][:12]), resto0, resto1)), flush=True)


def resumo(prefixo):
    import glob, collections
    L = []
    for f in sorted(glob.glob(prefixo + "*.txt")):
        L += [l.strip().split("|")[1:] for l in open(f, encoding="utf-8") if l.startswith("Q|")]
    G = collections.OrderedDict()
    for t in L: G.setdefault(t[1], []).append(t)
    print("| grupo | quadros | manga × tronco: quadros com v dentro, antes → depois (pior) | roupa × pele: quadros, antes → depois (pior) | rente (< 2 mm), pior | área mín–máx | triângulos fora / viradas (pior quadro) | silhueta máx por vista: frente / trás / esq. / dir. / baixo / cima (mm) |")
    print("|---|---|---|---|---|---|---|---|")
    for g, T in G.items():
        f = lambda k: np.array([float(t[k]) for t in T])
        print(f"| {g} | {len(T)} | {int((f(2)>0).sum())} → {int((f(4)>0).sum())} ({int(f(2).max())} v {f(3).max():.1f} mm → {int(f(4).max())} v {f(5).max():.1f} mm) | {int((f(6)>0).sum())} → {int((f(7)>0).sum())} ({int(f(6).max())} → {int(f(7).max())} v) | {int(f(8).max())} v | "
              f"{f(9).min():.2f}–{f(10).max():.2f} | {int(f(11).max())} / {int(f(12).max())} | " + " / ".join(f"{f(k).max():.0f}" for k in range(13, 19)) + f" | resto (barra/gola) pior: {int(f(21).max())} → {int(f(22).max())} v |")
    return G


if __name__ == "__main__":
    if sys.argv[1] == "corpo": corpo()
    elif sys.argv[1] == "criar": criar(sys.argv[2], **{k: float(v) for k, v in (a.split("=") for a in sys.argv[3:])})
    elif sys.argv[1] == "medir": medir(sys.argv[2], int(sys.argv[3]), int(sys.argv[4]))
    elif sys.argv[1] == "resumo": resumo(sys.argv[2])
