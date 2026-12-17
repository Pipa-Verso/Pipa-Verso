# P11 (25/11/2026) — medidor antes × depois da manga do moletom rec7sgn6, FORA do Blender (python do sistema, numpy+scipy).
# Reaproveita o medidor do P07 (tools/pedidos_2026-11-23/p07_pipas_fio/tronco_roupa.py): mesmos quadros reais do jogo (.obj
# gravados no Play: R_parado, BASE, BASE2, PUX, PUX2, V25 — nunca BASE3/PUX3), mesma régua de "dentro" (número de voltas, sem a
# costura da axila + 1 aresta), mesma pele (AvatarBase_recmdZ4c4ENEO817_6) levada ao quadro pelos ossos.
# A malha nova (mais vértices) é posada com as MESMAS transformações por osso de cada quadro (ajustadas na malha original).
# Medidas:
#  (1) manga × tronco da peça: vértices dentro e profundidade, por quadro;
#  (2) roupa × pele: vértices da peça dentro da pele posada, por quadro;
#  (3) razão de área (pano esticado/encolhido) de cada triângulo novo contra o triângulo original de onde ele saiu (achado pelo
#      UV), no mesmo quadro, descontada a fração de UV; e faces invertidas (normal virada > 90° contra o triângulo de origem);
#  (4) silhueta: diferença máxima (Hausdorff, 1 mm por pixel) em 6 vistas, original × nova, no repouso e em cada quadro;
#  (5) vértices e triângulos antes × depois.
# Uso: python p11_medir.py <novo.npz> [--rapido]      (novo.npz: pos, W, I, tri, uv no espaço/ordem do Unity; ver p11_exportar.py)
import sys, os, numpy as np
from scipy.spatial import cKDTree
AQ = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(AQ, "..", "p07_pipas_fio")); sys.path.insert(0, AQ)
_argv = sys.argv; sys.argv = sys.argv[:1]
import tronco_roupa as tr
sys.argv = _argv
import p11_asset, p11_menino as mn
PECA = "rec7sgn6TKR4EGZHs"
ASSET = os.path.join(tr.MAL, f"WardrobeGear_{PECA}_m_10.asset")
I4 = np.vstack([np.eye(3), np.zeros((1, 3))])


class MalhaArr(tr.Malha):
    """Malha do P07 montada a partir de vetores (pos, W, I, tri) com as bindposes da peça original."""
    def __init__(s, nome, pos, W, I, tri, bp, cls=None):
        s.nome = nome; s.nv = nv = len(pos); s.bp = list(bp); s.nb = len(bp); s.po = np.array([np.linalg.inv(M)[:3, 3] for M in bp])
        s.R = np.asarray(pos, float); s.W = np.asarray(W, float); s.I = np.asarray(I, int); s.tri = np.asarray(tri, int)
        s.D = np.zeros((nv, s.nb))
        for k in range(s.W.shape[1]): np.add.at(s.D, (np.arange(nv), s.I[:, k]), s.W[:, k])
        dom = s.I[np.arange(nv), np.argmax(s.W, 1)]; p = s.po[dom]
        s.cls = np.zeros(nv, int); s.cls[np.abs(p[:, 0]) > 0.17] = 1; s.cls[(np.abs(p[:, 0]) < 0.10) & (p[:, 1] > 0.85)] = 2
        if cls is not None: s.cls = np.asarray(cls, int)     # classes manga/tronco CONGELADAS nos pesos do original (régua não muda se os pesos mudam)
        c = s.cls[s.tri]; cost = np.zeros(nv, bool); cost[s.tri[((c == 1).any(1) & (c == 2).any(1))].ravel()] = True
        s.viz = cost.copy(); s.viz[s.tri[cost[s.tri].any(1)].ravel()] = True
        s.T = s.tri[(c == 2).all(1)]
        s.chave = [tuple(np.round(M, 3).ravel()) for M in s.bp]
        s._corpo = None
    def posar(s, A, R=None, D=None):
        """Pose pelo modelo exato do jogo (forma menino + ossos rígidos do quadro): ver p11_menino.py."""
        if R is None and D is None:
            if s._corpo is None: s._corpo = mn.Corpo(s.R, s.D, s.po)
            return s._corpo.posar(A)
        return mn.Corpo(s.R if R is None else R, s.D if D is None else D, s.po).posar(A)


_PELE_M = None
def pele_posar(Ap):
    global _PELE_M
    if _PELE_M is None: _PELE_M = mn.Corpo(tr.pele.R, tr.pele.D, tr.pele.po)
    return _PELE_M.posar(Ap)


_QUADROS = None
ROTULOS = [("R_parado", "parado (pipa_parado)"), ("BASE_Manu", "empinando"), ("BASE2_Manu", "empinando"), ("PUX_Manu", "puxando a linha"),
           ("PUX2_Manu", "puxando a linha"), ("V25", "puxando a linha"), ("NAT5", "jogo normal"), ("NAT5_PIOR", "PIOR quadro do jogo normal (pele real gravada)")]


def _obj(nome):
    f = os.path.join(tr.MED, nome)
    return np.array([[float(x) for x in l.split()[1:4]] for l in open(f) if l.startswith("v ")]) if os.path.exists(f) else None


def quadros(m0=None):
    """[(rótulo, estado, ossos da peça, ossos da pele)] — repouso (forma menino) + os quadros reais do jogo gravados pelo P07.
    Os ossos de cada quadro saem do ajuste do modelo exato do jogo (p11_menino.Corpo) no .obj da roupa gravado no Play
    (erro 0,00–0,01 mm); a pele usa os MESMOS ossos (conferido contra a pele real gravada em NAT5_PIOR: 0,01 mm)."""
    global _QUADROS
    if _QUADROS is not None: return _QUADROS
    pele = tr.pele; mr = [m_ for rot, est, m_, A, P, e in tr.quadros_ref if rot.endswith(PECA[:6])][0]
    G = mn.Corpo(mr.R, mr.D, mr.po); idx = {k: i for i, k in enumerate(mr.chave)}; par = np.array([idx.get(k, -1) for k in pele.chave])
    # osso da pele que a peça não tem (pernas, mãos, cabeça): usa o osso da peça mais perto (só para a pele continuar fechada
    # e no lugar; na axila/braço/tronco todos os ossos da pele existem na peça, lá a pele é exata)
    tem = np.where(par >= 0)[0]; viz_par = par.copy()
    for b in np.where(par < 0)[0]: viz_par[b] = par[tem[np.argmin(np.linalg.norm(pele.po[tem] - pele.po[b], axis=1))]]
    def levar(A):
        Ap = np.zeros((pele.nb * 4, 3))
        for b in range(pele.nb): Ap[b * 4:(b + 1) * 4] = A[viz_par[b] * 4:(viz_par[b] + 1) * 4]
        return Ap
    q = [("bind", "repouso (pose T, forma menino)", np.vstack([I4] * mr.nb), np.vstack([I4] * pele.nb))]; erros = {}
    for rot, est in ROTULOS:
        P = _obj(f"{rot}_WardrobeGear_{PECA}_0_quadro.obj")
        if P is None or len(P) != mr.nv: continue
        A, e = G.ajustar(P); erros[rot] = float(e.max()); q.append((rot, est, A, levar(A)))
    _QUADROS = q; quadros.mr = mr; quadros.erros = erros; quadros.par = par
    if os.environ.get("P11_ABRIR"):
        # POSE (25/11): os mesmos quadros com o braço esquerdo aberto N graus no ombro (como a correção do P04_PELE_BRACO); ver p11_pose.abrir
        import p11_pose as pp
        g = float(os.environ["P11_ABRIR"]); nomes_pele = pp.ler_ossos()[0]
        eg = [i for i, n in enumerate(pp.NOMES) if n.startswith("Left") and ("Arm" in n or "Hand" in n)]
        es = [i for i, n in enumerate(nomes_pele) if n.startswith("Left") and ("Arm" in n or "Hand" in n)]
        pg = mr.po + mn.campo(mr.po); ps = pele.po + mn.campo(pele.po)
        _QUADROS = [q[0]] + [(rot, est + f" +{g:.0f}° no ombro esq.", pp.abrir(A, g, pp.NOMES, pg, eg), pp.abrir(Ap, g, nomes_pele, ps, es)) for rot, est, A, Ap in q[1:]]
    return _QUADROS


def soldar(m):
    """Vértices coincidentes (costura de UV) contam como um só para a vizinhança da costura da axila."""
    _, g = np.unique(np.round(m.R, 6), axis=0, return_inverse=True); return g.ravel()


def dentro_solda(m, Q, margem=None):
    """Como tr.dentro, mas a faixa excluída junto à costura da axila usa a malha SOLDADA (costura + 1 aresta, sem buraco na
    costura de UV). Se 'margem' (m, no repouso) for dada, exclui em vez disso os vértices a menos de 'margem' da costura —
    régua de distância fixa, que não fica mais branda nem mais dura quando a malha ganha arestas."""
    g = soldar(m); tg = g[m.tri]; clsg = np.zeros(g.max() + 1, int); clsg[g] = m.cls
    c = clsg[tg]; costg = np.zeros(g.max() + 1, bool); costg[tg[((c == 1).any(1) & (c == 2).any(1))].ravel()] = True
    if margem is None:
        vizg = costg.copy(); vizg[tg[costg[tg].any(1)].ravel()] = True; viz = vizg[g]
    else:
        pc = m.R[costg[g]]; viz = cKDTree(pc).query(m.R)[0] < margem if len(pc) else np.zeros(m.nv, bool)
    idx = np.where((m.cls == 1) & ~viz)[0]; w = tr.voltas(Q, m.T, Q[idx]); d = idx[np.abs(w) > 0.5]
    tv = Q[m.cls == 2]; prof = [float(np.min(np.linalg.norm(tv - Q[i], axis=1))) for i in d]
    return d, max(prof, default=0.0)


def mascara(Q, tri, a, b, ox, oy, shape, px=0.001):
    x = (Q @ a - ox) / px; y = (Q @ b - oy) / px; M = np.zeros(shape, bool)
    for t in tri:
        X_, Y_ = x[t], y[t]; den = (Y_[1] - Y_[2]) * (X_[0] - X_[2]) + (X_[2] - X_[1]) * (Y_[0] - Y_[2])
        if abs(den) < 1e-9: continue
        gx, gy = np.meshgrid(np.arange(int(X_.min()), int(X_.max()) + 2), np.arange(int(Y_.min()), int(Y_.max()) + 2))
        l1 = ((Y_[1] - Y_[2]) * (gx - X_[2]) + (X_[2] - X_[1]) * (gy - Y_[2])) / den; l2 = ((Y_[2] - Y_[0]) * (gx - X_[2]) + (X_[0] - X_[2]) * (gy - Y_[2])) / den
        k = (l1 >= 0) & (l2 >= 0) & (l1 + l2 <= 1); M[gy[k], gx[k]] = True
    return M


def silhuetas(m0, Q0, m1, Q1):
    V, fr = tr.vistas(m0, Q0); out = {}
    for nome, d in V.items():
        a = np.cross(d, [0, 1, 0]) if abs(d[1]) < 0.9 else np.cross(d, fr); a /= np.linalg.norm(a); b = np.cross(d, a)
        allQ = np.vstack([Q0, Q1]); ox, oy = (allQ @ a).min() - 0.002, (allQ @ b).min() - 0.002
        shape = (int(((allQ @ b).max() - oy) / 0.001) + 4, int(((allQ @ a).max() - ox) / 0.001) + 4)
        c0 = tr.contorno(mascara(Q0, m0.tri, a, b, ox, oy, shape)); c1 = tr.contorno(mascara(Q1, m1.tri, a, b, ox, oy, shape))
        out[nome] = float(max(cKDTree(c1).query(c0)[0].max(), cKDTree(c0).query(c1)[0].max()))
    return out


def pais_por_uv(uv0, tri0, uv1, tri1):
    """Para cada triângulo novo, o triângulo original que contém o centro dele no UV (mesma ilha)."""
    c1 = uv1[tri1].mean(1); c0 = uv0[tri0].mean(1); kd = cKDTree(c0); pai = np.full(len(tri1), -1)
    A, B, C = uv0[tri0[:, 0]], uv0[tri0[:, 1]], uv0[tri0[:, 2]]
    den = (B[:, 1] - C[:, 1]) * (A[:, 0] - C[:, 0]) + (C[:, 0] - B[:, 0]) * (A[:, 1] - C[:, 1])
    for n, p in enumerate(c1):
        _, js = kd.query(p, k=min(24, len(tri0))); melhor = (1e9, -1)
        for j in js:
            if abs(den[j]) < 1e-14: continue
            l1 = ((B[j, 1] - C[j, 1]) * (p[0] - C[j, 0]) + (C[j, 0] - B[j, 0]) * (p[1] - C[j, 1])) / den[j]
            l2 = ((C[j, 1] - A[j, 1]) * (p[0] - C[j, 0]) + (A[j, 0] - C[j, 0]) * (p[1] - C[j, 1])) / den[j]
            fora = max(0, -l1) + max(0, -l2) + max(0, l1 + l2 - 1)
            if fora < melhor[0]: melhor = (fora, j)
            if fora == 0: break
        pai[n] = melhor[1]
    return pai


def pai_ponto(uv0, tri0, pts):
    """Para cada ponto de UV: (triângulo original que o contém, coordenadas baricêntricas)."""
    c0 = uv0[tri0].mean(1); kd = cKDTree(c0); A, B, C = uv0[tri0[:, 0]], uv0[tri0[:, 1]], uv0[tri0[:, 2]]
    den = (B[:, 1] - C[:, 1]) * (A[:, 0] - C[:, 0]) + (C[:, 0] - B[:, 0]) * (A[:, 1] - C[:, 1]); out = []
    for p in pts:
        _, js = kd.query(p, k=min(32, len(tri0))); melhor = (1e9, -1, None)
        for j in js:
            if abs(den[j]) < 1e-14: continue
            l1 = ((B[j, 1] - C[j, 1]) * (p[0] - C[j, 0]) + (C[j, 0] - B[j, 0]) * (p[1] - C[j, 1])) / den[j]
            l2 = ((C[j, 1] - A[j, 1]) * (p[0] - C[j, 0]) + (A[j, 0] - C[j, 0]) * (p[1] - C[j, 1])) / den[j]
            fora = max(0, -l1) + max(0, -l2) + max(0, l1 + l2 - 1)
            if fora < melhor[0]: melhor = (fora, j, (l1, l2, 1 - l1 - l2))
            if fora < 1e-9: break
        out.append(melhor)
    return out


def classes_congeladas(m0, uv0, z):
    """Classe (manga/tronco/nenhum) de cada vértice da malha nova pelos pesos do ORIGINAL: vértice original = a dele;
    vértice novo = a do osso dominante dos pesos originais interpolados no triângulo de origem (achado pelo UV)."""
    orig = z["orig"]; cls = np.zeros(len(orig), int); o = orig >= 0; cls[o] = m0.cls[orig[o]]
    nn = np.where(~o)[0]
    if len(nn):
        dom_cls = np.zeros(m0.nb, int); p = m0.po; dom_cls[np.abs(p[:, 0]) > 0.17] = 1; dom_cls[(np.abs(p[:, 0]) < 0.10) & (p[:, 1] > 0.85)] = 2
        for i, (fora, j, bar) in zip(nn, pai_ponto(uv0, m0.tri, z["uv"][nn, :2])):
            D = sum(bar[k] * m0.D[m0.tri[j][k]] for k in range(3)); cls[i] = dom_cls[int(np.argmax(D))]
    return cls


def area3(Q, T): return 0.5 * np.linalg.norm(np.cross(Q[T[:, 1]] - Q[T[:, 0]], Q[T[:, 2]] - Q[T[:, 0]]), axis=1)
def area2(uv, T):
    a, b, c = uv[T[:, 0]], uv[T[:, 1]], uv[T[:, 2]]; return 0.5 * np.abs((b[:, 0] - a[:, 0]) * (c[:, 1] - a[:, 1]) - (c[:, 0] - a[:, 0]) * (b[:, 1] - a[:, 1]))
def nface(Q, T):
    n = np.cross(Q[T[:, 1]] - Q[T[:, 0]], Q[T[:, 2]] - Q[T[:, 0]]); return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)


def carregar_novo(f, bp, m0=None, uv0=None):
    z = np.load(f); cls = classes_congeladas(m0, uv0, z) if m0 is not None else None
    return MalhaArr(os.path.basename(f), z["pos"], z["W"], z["I"], z["tri"], bp, cls), z["uv"][:, :2]


def medir(f_novo, rapido=False, saida=sys.stdout, f_ref=None):
    a = p11_asset.ler_asset(ASSET); m0 = MalhaArr("original", a["pos"], a["W"], a["I"], a["tri"], a["bp"]); uv0 = a["uv"][:, :2]
    m1, uv1 = carregar_novo(f_novo, a["bp"], m0, uv0); pele = tr.pele; z = np.load(f_novo)
    P = lambda *x: print(*x, file=saida, flush=True)
    # (3) área e faces: referência = a MESMA malha (mesma topologia) antes de mexer (f_ref: a peça só com os loops, forma e pesos
    # do original). Triângulo a triângulo, sem procurar "pai" pelo UV (a busca pelo UV errava: as mangas esquerda e direita
    # dividem o mesmo UV e a conta acusava 0,70–1,52x sem nada ter mexido).
    mref = None
    if f_ref is not None:
        zr = np.load(f_ref)
        if zr["tri"].shape == m1.tri.shape and np.array_equal(zr["tri"], m1.tri):
            mref = MalhaArr("ref", zr["pos"], zr["W"], zr["I"], zr["tri"], a["bp"], m1.cls)
    P(f"## (5) malha: original {m0.nv} vértices / {len(m0.tri)} triângulos -> nova {m1.nv} vértices / {len(m1.tri)} triângulos "
      f"(+{m1.nv - m0.nv} v, +{len(m1.tri) - len(m0.tri)} tri)")
    pai = pais_por_uv(uv0, m0.tri, uv1, m1.tri)
    cen1 = m1.R[m1.tri].mean(1); cen0 = m0.R[m0.tri].mean(1)
    mexido = (np.linalg.norm(cen1 - cen0[pai], axis=1) > 1e-5) | (np.abs(area3(m1.R, m1.tri) - area3(m0.R, m0.tri)[pai]) > 1e-9)
    fuv = area2(uv1, m1.tri) / np.maximum(area2(uv0, m0.tri)[pai], 1e-15)        # fração do UV do pai que o filho ocupa
    ar0 = area3(m0.R, m0.tri)[pai] * fuv                                          # área de repouso original que cabe a cada triângulo novo
    orig = z["orig"]; o = orig >= 0
    dv = np.zeros(m1.nv); dv[o] = np.linalg.norm(m1.R[o] - m0.R[orig[o]], axis=1)
    dW = np.zeros(m1.nv); dW[o] = np.abs(m1.D[o] - m0.D[orig[o]]).max(1)
    P(f"vértices originais que saíram do lugar: {int((dv > 1e-6).sum())} de {m0.nv} (máx {dv.max()*1000:.1f} mm); com peso diferente: {int((dW > 1e-3).sum())}; "
      f"vértices novos: {int((~o).sum())}; triângulos novos/mexidos: {int(mexido.sum())} (os outros {int((~mexido).sum())} são idênticos ao original)")
    zona0 = (np.abs(m0.R[:, 0]) > 0.11) & (np.abs(m0.R[:, 0]) < 0.34) & (m0.R[:, 1] > 0.84)
    R1ref = m1.R.copy(); R1ref[o] = m0.R[orig[o]]                                # zona pela posição ORIGINAL (vértice novo: a dele)
    zona1 = (np.abs(R1ref[:, 0]) > 0.11) & (np.abs(R1ref[:, 0]) < 0.34) & (R1ref[:, 1] > 0.80)
    P("| quadro | estado | (1) manga×tronco ANTES | (1) DEPOIS (régua P07) | (1) DEPOIS, régua dura | (2) roupa×pele na axila/manga: antes → depois (novos) | (2) peça inteira | "
      "(3) área nova/original | (3) fora de 0,6–1,6 | (3) faces viradas | (4) silhueta máx (vista) |")
    P("|---|---|---|---|---|---|---|---|---|---|---|")
    res = []
    for rot, est, A, Ap in quadros(m0):
        Q0 = m0.posar(A); Q1 = m1.posar(A)
        d0, p0 = dentro_solda(m0, Q0); d1, p1 = dentro_solda(m1, Q1); e1, q1 = dentro_solda(m1, Q1, 0.0)
        S = pele_posar(Ap)
        w0 = np.abs(tr.voltas(S, pele.tri, Q0)) > 0.5; w1 = np.abs(tr.voltas(S, pele.tri, Q1)) > 0.5
        ja = np.zeros(m1.nv, bool); ja[o] = w0[orig[o]]                           # vértice original que já estava dentro da pele
        novos_p = int((w1 & zona1 & ~ja).sum())
        if mref is not None:
            Qr = mref.posar(A); mx = (np.linalg.norm(m1.R - mref.R, axis=1) > 1e-6) | (np.abs(m1.D - mref.D).max(1) > 1e-4); tm = mx[m1.tri].any(1)
            ar_ = area3(Qr, m1.tri); rep = area3(mref.R, m1.tri); sref = ar_ / np.maximum(rep, 1e-15)
            usa = tm if rot == "bind" else (tm & (sref >= 0.5) & (sref <= 2.0))      # nas poses: só onde o original não amassa sozinho
            r = (area3(Q1, m1.tri) / np.maximum(ar_, 1e-15))[usa]
            vir = int((np.einsum("ij,ij->i", nface(Q1, m1.tri), nface(Qr, m1.tri)) < 0)[usa].sum())
            nota = "" if rot == "bind" else f" (em {int(usa.sum())} de {int(tm.sum())} triângulos mexidos; os outros o original já amassa/estica na pose)"
        elif rot == "bind":
            # repouso: área nova / área original do mesmo pano (pelo UV); é a medida (3) que vale
            # (25/11: comparar com o original NA MESMA forma menino; contra o repouso do asset a conta acusava 76 triângulos
            #  "fora" mesmo sem mexer em nada, só pela forma menino)
            r = area3(Q1, m1.tri)[mexido] / np.maximum((area3(Q0, m0.tri)[pai] * fuv)[mexido], 1e-15)
            vir = int((np.einsum("ij,ij->i", nface(Q1, m1.tri), nface(Q0, m0.tri)[pai]) < 0)[mexido].sum()); nota = ""
        else:
            # pose: compara com o ORIGINAL na mesma pose, só onde o original não está amassado/esticado pela própria pose
            s0 = area3(Q0, m0.tri)[pai] / np.maximum(area3(m0.R, m0.tri)[pai], 1e-15); s1 = area3(Q1, m1.tri) / np.maximum(ar0, 1e-15)
            bom = mexido & (s0 >= 0.5) & (s0 <= 2.0); r = (s1 / np.maximum(s0, 1e-9))[bom]
            vir = int((np.einsum("ij,ij->i", nface(Q1, m1.tri), nface(Q0, m0.tri)[pai]) < 0)[bom].sum())
            am0 = float((ar0 * (s0 < 0.3))[mexido].sum() / ar0[mexido].sum() * 100); am1 = float((ar0 * (s1 < 0.3))[mexido].sum() / ar0[mexido].sum() * 100)
            nota = f" ; pano amassado (<0,3 do repouso): {am0:.1f}% → {am1:.1f}%"
        fora = int(((r < 0.6) | (r > 1.6)).sum()) if len(r) else 0
        sil = {} if rapido else silhuetas(m0, Q0, m1, Q1); sm = max(sil.items(), key=lambda kv: kv[1]) if sil else ("-", float("nan"))
        P(f"| {rot} | {est} | {len(d0)} v, {p0*1000:.1f} mm | {len(d1)} v, {p1*1000:.1f} mm | {len(e1)} v, {q1*1000:.1f} mm | "
          f"{int((w0 & zona0).sum())} → {int((w1 & zona1).sum())} ({novos_p}) | {int(w0.sum())} → {int(w1.sum())} | "
          f"{(r.min() if len(r) else 1):.2f}–{(r.max() if len(r) else 1):.2f}{nota} | {fora} de {len(r)} | {vir} | {sm[1]:.1f} mm ({sm[0]}) |")
        if sil: P("|  |  |  |  |  |  |  |  |  |  | " + ", ".join(f"{k} {v:.1f}" for k, v in sil.items()) + " |")
        res.append(dict(rot=rot, est=est, antes=(len(d0), p0), depois=(len(d1), p1), dura=(len(e1), q1), pele=(int((w0 & zona0).sum()), int((w1 & zona1).sum()), novos_p),
                        area=(float(r.min()) if len(r) else 1, float(r.max()) if len(r) else 1), fora=fora, viradas=vir, sil=sil, dentro=d1, dentro_dura=e1))
    return m0, m1, res


if __name__ == "__main__":
    medir(sys.argv[1], "--rapido" in sys.argv)
