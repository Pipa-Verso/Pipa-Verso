# P07 / BUG-ROUPA-NPC-AXILA (25/11): corrigir manga × tronco SEM mexer no que se vê, FORA do Unity.
# Em vez de mexer na manga (visível), RECOLHE O TRONCO da própria peça debaixo da manga:
#   (a) vértices do tronco da roupa que NUNCA aparecem (6 vistas ortográficas, sem nada da peça na frente, em todos os quadros:
#       repouso, empinando, puxando) recuam até a pele do tronco + FOLGA (1,5 mm), no repouso;
#   (b) se sobrar: a "barriga" da manga sobe para perto da pele do braço, só nos vértices da manga que nunca aparecem;
#   (c) se sobrar: pesos da axila (regra do AxilaRoupa) só nos vértices da manga que nunca aparecem.
# Quadros: os .obj gravados no Play (a peça posada; o ajuste afim por osso dá os ossos daquele quadro) e, para as peças de tronco
# com manga sem .obj gravado, os MESMOS ossos dos quadros do moletom/camiseta levados a elas pelo bindpose (mesmo esqueleto).
# Mede por peça × estado × variante: manga dentro do tronco (voltas, sem a costura + 1 aresta), deslocamento VISÍVEL e silhueta
# (régua nova), roupa dentro da PELE (o tronco recolhido não pode entrar no corpo: voltas contra a pele posada no mesmo quadro).
# Grava os deslocamentos de repouso que passarem em medidas/tronco_roupa_<peça>.txt (índice dx dy dz) para o Unity.
# Uso: python tronco_roupa.py [peça ...]   (sem argumento: todas as de tronco com manga)
import sys, os, re, glob, struct, numpy as np
from scipy.spatial import cKDTree
AQ = os.path.dirname(os.path.abspath(__file__)); MED = os.path.join(AQ, "medidas")
MAL = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/AvatarProprio/Malhas"
PELE = os.path.join(MAL, "AvatarBase_recmdZ4c4ENEO817_6.asset")
FOLGA = 0.0015; LIM = 0.010
TAM = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}; FMT = {0: "f", 1: "e", 2: "B", 4: "H", 6: "B", 8: "H", 10: "I"}
RXBP = r"- e00: (\S+)\n\s*e01: (\S+)\n\s*e02: (\S+)\n\s*e03: (\S+)\n\s*e10: (\S+)\n\s*e11: (\S+)\n\s*e12: (\S+)\n\s*e13: (\S+)\n\s*e20: (\S+)\n\s*e21: (\S+)\n\s*e22: (\S+)\n\s*e23: (\S+)\n\s*e30: (\S+)\n\s*e31: (\S+)\n\s*e32: (\S+)\n\s*e33: (\S+)"

class Malha:
    def __init__(s, f):
        txt = open(f, encoding="utf-8").read(); s.nome = os.path.basename(f)
        campo = lambda n: re.search(r"\n\s*" + n + r":\s*([0-9a-f]+)", txt).group(1)
        s.nv = nv = int(re.search(r"m_VertexCount: (\d+)", txt).group(1))
        s.bp = [np.array([float(x) for x in m.groups()]).reshape(4, 4) for m in re.finditer(RXBP, txt)]; s.nb = len(s.bp)
        s.po = np.array([np.linalg.inv(M)[:3, 3] for M in s.bp])
        data = bytes.fromhex(campo("_typelessdata")); ib = bytes.fromhex(campo("m_IndexBuffer"))
        bl = txt[txt.index("m_Channels:"):txt.index("m_DataSize:")]
        ch = [tuple(int(x) for x in m) for m in re.findall(r"stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", bl)]
        passo = {}
        for st, o, fm, d in ch:
            if d: passo[st] = max(passo.get(st, 0), o + TAM[fm] * (d & 15))
        ini = {}; p = 0
        for st in sorted(passo): p = (p + 15) // 16 * 16; ini[st] = p; p += passo[st] * nv
        def ler(c):
            st, o, fm, d = ch[c]; d &= 15
            return np.array([struct.unpack_from("<%d%s" % (d, FMT[fm]), data, ini[st] + i * passo[st] + o) for i in range(nv)], float), fm
        s.R = ler(0)[0][:, :3]; W, fw = ler(12); s.I = ler(13)[0].astype(int)
        W = W / (65535.0 if fw == 4 else 255.0 if fw == 2 else 1.0); s.W = W / W.sum(1, keepdims=True)
        s.tri = np.array(struct.unpack_from("<%dH" % (len(ib) // 2) if len(ib) // 2 * 2 == len(ib) and nv < 65536 else "<%dI" % (len(ib) // 4), ib)).reshape(-1, 3)
        s.D = np.zeros((nv, s.nb))
        for k in range(4): np.add.at(s.D, (np.arange(nv), s.I[:, k]), s.W[:, k])
        dom = s.I[np.arange(nv), np.argmax(s.W, 1)]; p = s.po[dom]
        s.cls = np.zeros(nv, int); s.cls[np.abs(p[:, 0]) > 0.17] = 1; s.cls[(np.abs(p[:, 0]) < 0.10) & (p[:, 1] > 0.85)] = 2
        c = s.cls[s.tri]; cost = np.zeros(nv, bool); cost[s.tri[((c == 1).any(1) & (c == 2).any(1))].ravel()] = True
        s.viz = cost.copy(); s.viz[s.tri[cost[s.tri].any(1)].ravel()] = True
        s.T = s.tri[(c == 2).all(1)]
        s.chave = [tuple(np.round(M, 3).ravel()) for M in s.bp]
    def H(s, R=None): R = s.R if R is None else R; return np.hstack([R, np.ones((s.nv, 1))])
    def posar(s, A, R=None, D=None):
        D = s.D if D is None else D
        return ((D[:, :, None] * s.H(R)[:, None, :]).reshape(s.nv, s.nb * 4)) @ A
    def ajustar(s, P):
        X = (s.D[:, :, None] * s.H()[:, None, :]).reshape(s.nv, s.nb * 4); A, *_ = np.linalg.lstsq(X, P, rcond=None)
        return A, np.median(np.linalg.norm(X @ A - P, axis=1))
    def levar(s, outra, A):  # afins de 'outra' (por osso) para os ossos desta malha, pelo bindpose; osso sem par = identidade
        B = np.zeros((s.nb * 4, 3)); ok = 0; idx = {k: i for i, k in enumerate(outra.chave)}
        for b, k in enumerate(s.chave):
            if k in idx: B[b * 4:(b + 1) * 4] = A[idx[k] * 4:(idx[k] + 1) * 4]; ok += 1
            else: B[b * 4:(b + 1) * 4] = np.vstack([np.eye(3), np.zeros((1, 3))])
        return B, ok

def voltas(Q, T, pts):
    if len(T) == 0 or len(pts) == 0: return np.zeros(len(pts))
    A_, B_, C_ = Q[T[:, 0]], Q[T[:, 1]], Q[T[:, 2]]; out = np.zeros(len(pts))
    for n, p in enumerate(pts):
        a, b, c = A_ - p, B_ - p, C_ - p; la, lb, lc = [np.linalg.norm(x, axis=1) for x in (a, b, c)]
        num = np.einsum("ij,ij->i", a, np.cross(b, c)); den = la * lb * lc + np.einsum("ij,ij->i", a, b) * lc + np.einsum("ij,ij->i", a, c) * lb + np.einsum("ij,ij->i", b, c) * la
        out[n] = (2 * np.arctan2(num, den)).sum() / (4 * np.pi)
    return out
def dentro(m, Q):
    idx = np.where((m.cls == 1) & ~m.viz)[0]; w = voltas(Q, m.T, Q[idx]); d = idx[np.abs(w) > 0.5]
    tv = Q[m.cls == 2]; prof = [float(np.min(np.linalg.norm(tv - Q[i], axis=1))) for i in d]
    return d, max(prof, default=0.0)
def normais(Q, tri):
    fn = np.cross(Q[tri[:, 1]] - Q[tri[:, 0]], Q[tri[:, 2]] - Q[tri[:, 0]]); vn = np.zeros_like(Q)
    for k in range(3): np.add.at(vn, tri[:, k], fn)
    return vn / np.maximum(np.linalg.norm(vn, axis=1, keepdims=True), 1e-12)
def vistas(m, Q):
    lE = (m.cls == 1) & (m.po[m.I[:, 0], 0] > 0); lD = (m.cls == 1) & (m.po[m.I[:, 0], 0] < 0)
    lat = (Q[lE].mean(0) - Q[lD].mean(0)) if lE.any() and lD.any() else np.array([1., 0, 0]); lat[1] = 0; lat /= np.linalg.norm(lat)
    up = np.array([0, 1., 0]); fr = np.cross(lat, up); fr /= np.linalg.norm(fr)
    return {"frente": fr, "trás": -fr, "esquerda": lat, "direita": -lat, "de baixo": -up, "de cima": up}, fr
def visiveis(m, Q, d, cand):
    A_, B_, C_ = Q[m.tri[:, 0]], Q[m.tri[:, 1]], Q[m.tri[:, 2]]; e1, e2 = B_ - A_, C_ - A_
    pv = np.cross(d, e2); det = np.einsum("ij,ij->i", e1, pv); ok = np.abs(det) > 1e-12; inv = np.where(ok, 1 / np.where(ok, det, 1), 0)
    vis = np.zeros(m.nv, bool)
    for i in cand:
        o = Q[i] + d * 1e-4; s_ = o - A_; u = np.einsum("ij,ij->i", s_, pv) * inv; qv = np.cross(s_, e1); v = np.einsum("j,ij->i", d, qv) * inv
        t = np.einsum("ij,ij->i", e2, qv) * inv
        vis[i] = not (ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (t > 2e-3) & ~(m.tri == i).any(1)).any()
    return vis
def mascara(m, Q, a, b, ox, oy, px=0.001):
    x = (Q @ a - ox) / px; y = (Q @ b - oy) / px; M = np.zeros((int(y.max()) + 3, int(x.max()) + 3), bool)
    for t in m.tri:
        X_, Y_ = x[t], y[t]; den = (Y_[1] - Y_[2]) * (X_[0] - X_[2]) + (X_[2] - X_[1]) * (Y_[0] - Y_[2])
        if abs(den) < 1e-9: continue
        gx, gy = np.meshgrid(np.arange(int(X_.min()), int(X_.max()) + 2), np.arange(int(Y_.min()), int(Y_.max()) + 2))
        l1 = ((Y_[1] - Y_[2]) * (gx - X_[2]) + (X_[2] - X_[1]) * (gy - Y_[2])) / den; l2 = ((Y_[2] - Y_[0]) * (gx - X_[2]) + (X_[0] - X_[2]) * (gy - Y_[2])) / den
        k = (l1 >= 0) & (l2 >= 0) & (l1 + l2 <= 1); M[gy[k], gx[k]] = True
    return M
def contorno(M):
    e = M.copy(); e[1:-1, 1:-1] = M[1:-1, 1:-1] & ~(M[:-2, 1:-1] & M[2:, 1:-1] & M[1:-1, :-2] & M[1:-1, 2:]); return np.argwhere(e & M)
def silhueta(m, Q0, Q1, d, fr):
    a = np.cross(d, [0, 1, 0]) if abs(d[1]) < 0.9 else np.cross(d, fr); a /= np.linalg.norm(a); b = np.cross(d, a)
    allQ = np.vstack([Q0, Q1]); ox, oy = (allQ @ a).min() - 0.002, (allQ @ b).min() - 0.002
    c0, c1 = contorno(mascara(m, Q0, a, b, ox, oy)), contorno(mascara(m, Q1, a, b, ox, oy))
    return max(cKDTree(c1).query(c0)[0].max(), cKDTree(c0).query(c1)[0].max())   # mm (pixel de 1 mm)
def ponto_tri(p, a, b, c):  # ponto mais perto de p no triângulo abc (Ericson)
    ab, ac, ap = b - a, c - a, p - a; d1, d2 = ab @ ap, ac @ ap
    if d1 <= 0 and d2 <= 0: return a
    bp_ = p - b; d3, d4 = ab @ bp_, ac @ bp_
    if d3 >= 0 and d4 <= d3: return b
    vc = d1 * d4 - d3 * d2
    if vc <= 0 and d1 >= 0 and d3 <= 0: return a + d1 / (d1 - d3) * ab
    cp = p - c; d5, d6 = ab @ cp, ac @ cp
    if d6 >= 0 and d5 <= d6: return c
    vb = d5 * d2 - d1 * d6
    if vb <= 0 and d2 >= 0 and d6 <= 0: return a + d2 / (d2 - d6) * ac
    va = d3 * d6 - d5 * d4
    if va <= 0 and (d4 - d3) >= 0 and (d5 - d6) >= 0: return b + (d4 - d3) / ((d4 - d3) + (d5 - d6)) * (c - b)
    den = 1 / (va + vb + vc); return a + ab * vb * den + ac * vc * den
def mais_perto(R, T, pts):
    cen = (R[T[:, 0]] + R[T[:, 1]] + R[T[:, 2]]) / 3; kd = cKDTree(cen); out = []
    for p in pts:
        _, js = kd.query(p, k=min(40, len(T))); best = None
        for j in np.atleast_1d(js):
            q = ponto_tri(p, *R[T[j]]); dd = np.linalg.norm(q - p)
            if best is None or dd < best[0]: best = (dd, q)
        out.append(best[1])
    return np.array(out)

# --------------------------------------------------------------------------------------------------- quadros
pele = Malha(PELE)
REF = {"rec7sgn6TKR4EGZHs": ["BASE_Manu", "BASE2_Manu", "PUX_Manu", "PUX2_Manu", "R_parado", "V25"],
       "9e0747efefb53aac": ["BASE_Vitor", "BASE2_Vitor", "PUX_Vitor", "PUX2_Vitor", "A_S2"]}
def estado(rot): return "parado" if rot.startswith("R_parado") else "puxando" if rot.startswith(("PUX", "V2", "V3", "R_")) else "empinando"
quadros_ref = []   # (rótulo, estado, malha ref, afim)
for peca, rots in REF.items():
    mr = Malha(sorted(glob.glob(os.path.join(MAL, f"WardrobeGear_{peca}_m_10.asset")))[0])
    for r in rots:
        f = os.path.join(MED, f"{r}_WardrobeGear_{peca}_0_quadro.obj")
        if not os.path.exists(f): continue
        P = np.array([[float(x) for x in l.split()[1:4]] for l in open(f) if l.startswith("v ")])
        if len(P) != mr.nv: continue
        A, e = mr.ajustar(P); quadros_ref.append((r + "·" + peca[:6], estado(r), mr, A, P if True else None, e))
print("quadros de referência:", [(q[0], q[1], f"{q[5]*1000:.1f} mm") for q in quadros_ref])

def pecas_com_manga():
    out = []
    for f in sorted(glob.glob(os.path.join(MAL, "WardrobeGear_*.asset"))):
        if "_m_" not in os.path.basename(f) and os.path.exists(f.replace("WardrobeGear_", "WardrobeGear_").replace(".asset", "")): pass
        try: txt = open(f, encoding="utf-8").read(200000)
        except Exception: continue
        po = [np.linalg.inv(np.array([float(x) for x in m.groups()]).reshape(4, 4))[:3, 3] for m in re.finditer(RXBP, txt)]
        if po and sum(1 for p in po if abs(p[0]) > 0.17 and p[1] > 0.9) >= 2 and sum(1 for p in po if abs(p[0]) < 0.10 and p[1] > 0.85) >= 1: out.append(f)
    return out

def avaliar(m, nomeP, Rv, Dv, quadros, pele_ok=True):
    """Para uma variante (repouso novo Rv, pesos Dv): por estado → dentro, prof, visível, silhueta, roupa dentro da pele."""
    res = {}
    for rot, est, A, Ap in quadros:
        Q0 = m.posar(A); Q1 = m.posar(A, Rv, Dv); d1, p1 = dentro(m, Q1)
        desl = np.linalg.norm(Q1 - Q0, axis=1); cand = np.where(desl > 0.001)[0]; vis_m = 0.0; sil = 0.0
        if len(cand):
            V, fr = vistas(m, Q0)
            for nome, dv in V.items():
                v = visiveis(m, Q0, dv, cand) | visiveis(m, Q1, dv, cand)
                if v.any(): vis_m = max(vis_m, float(desl[v].max()))
                sil = max(sil, silhueta(m, Q0, Q1, dv, fr))
        # roupa dentro da pele: vértices que se mexeram, contra a pele posada com os mesmos ossos
        npele = 0
        if len(cand) and Ap is not None:
            S = pele.posar(Ap); w = voltas(S, pele.tri, Q1[cand]); npele = int((np.abs(w) > 0.5).sum())
        r = res.setdefault(est, [0, 0.0, 0.0, 0.0, 0, 0])
        r[0] = max(r[0], len(d1)); r[1] = max(r[1], p1); r[2] = max(r[2], vis_m); r[3] = max(r[3], sil); r[4] = max(r[4], npele); r[5] += 1
    return res

def escondidos(m, quadros, cand):
    """Vértices de 'cand' que NÃO aparecem em nenhuma das 6 vistas em nenhum quadro (nem no repouso)."""
    vis = np.zeros(m.nv, bool)
    for rot, est, A, Ap in quadros:
        Q = m.posar(A); V, _ = vistas(m, Q)
        for dv in V.values(): vis |= visiveis(m, Q, dv, cand)
    h = np.zeros(m.nv, bool); h[cand] = True; return h & ~vis

def rodar(f):
    m = Malha(f); peca = re.search(r"WardrobeGear_(\w+?)_(m_)?\d+\.asset", os.path.basename(f)).group(1)
    quadros = [("bind", "bind (pose T do asset)", np.vstack([np.vstack([np.eye(3), np.zeros((1, 3))])] * m.nb), np.vstack([np.vstack([np.eye(3), np.zeros((1, 3))])] * pele.nb))]
    proprio = 0
    for rot, est, mr, A, P, e in quadros_ref:
        if mr.nome == m.nome:   # a própria peça: ajusta no próprio .obj
            Am = A; proprio += 1
        else:
            Am, ok = m.levar(mr, A)
            if ok < m.nb * 0.6: continue
        Ap, okp = pele.levar(mr, A)
        quadros.append((rot, est, Am, Ap))
    if (m.cls == 1).sum() == 0 or (m.cls == 2).sum() == 0: return None
    # região: tronco a < 12 cm da manga, manga a < 12 cm do tronco (no repouso)
    kdM = cKDTree(m.R[m.cls == 1]); kdT = cKDTree(m.R[m.cls == 2])
    candT = np.where((m.cls == 2) & (kdM.query(m.R)[0] < 0.12))[0]; candM = np.where((m.cls == 1) & (kdT.query(m.R)[0] < 0.12))[0]
    # a pose T do asset (bind) não aparece no jogo: o 'escondido' vale nos quadros de jogo (parado, empinando, puxando)
    hT = escondidos(m, quadros[1:], candT); hM = escondidos(m, quadros[1:], candM)
    # (a) tronco escondido recua até a pele do tronco + FOLGA
    Tp = pele.tri[(pele.cls[pele.tri] == 2).all(1)]; Ta = pele.tri[(pele.cls[pele.tri] == 1).any(1)]
    Ra = m.R.copy(); idx = np.where(hT)[0]
    if len(idx):
        q = mais_perto(pele.R, Tp, m.R[idx]); dd = np.linalg.norm(m.R[idx] - q, axis=1)
        for n, i in enumerate(idx):
            if dd[n] > FOLGA: Ra[i] = q[n] + (m.R[i] - q[n]) / dd[n] * FOLGA
    # (b) barriga da manga escondida sobe até a pele do braço + 10 mm (até 35 mm)
    Rb = Ra.copy(); nR = normais(m.R, m.tri); idx = np.where(hM & (nR[:, 1] < -0.3))[0]
    if len(idx):
        q = mais_perto(pele.R, Ta, m.R[idx]); dd = np.linalg.norm(m.R[idx] - q, axis=1)
        for n, i in enumerate(idx):
            anda = min(0.035, max(0.0, dd[n] - 0.010))
            if anda > 0: Rb[i] = m.R[i] + (q[n] - m.R[i]) / dd[n] * anda
    # (c) pesos da axila só na manga escondida (Raio 0,10, Força 0,9)
    Dc = m.D.copy(); tvi = np.where(m.cls == 2)[0]
    for i in np.where(hM)[0]:
        d = np.linalg.norm(m.R[tvi] - m.R[i], axis=1); j = np.argmin(d)
        if d[j] >= 0.10: continue
        f_ = 0.9 * (1 - d[j] / 0.10); row = (1 - f_) * m.D[i] + f_ * m.D[tvi[j]]; top = np.argsort(row)[::-1][:4]
        nova = np.zeros(m.nb); nova[top] = row[top]; Dc[i] = nova / nova.sum()
    out = {"peça": peca, "malha": m.nome, "quadros": len(quadros), "próprios": proprio, "tronco escondido": int(hT.sum()), "manga escondida": int(hM.sum()), "var": {}}
    for nomeV, Rv, Dv in (("antes", m.R, m.D), ("(a) tronco", Ra, m.D), ("(a)+(b)", Rb, m.D), ("(a)+(b)+(c)", Rb, Dc)):
        out["var"][nomeV] = avaliar(m, peca, Rv, Dv, quadros)
    out["deltas"] = {"(a) tronco": Ra - m.R, "(a)+(b)": Rb - m.R}
    return out

if __name__ == "__main__":
    alvo = sys.argv[1:]
    fs = [f for f in pecas_com_manga() if ("_m_10" in f or "_m_" in f)] if not alvo else [sorted(glob.glob(os.path.join(MAL, f"WardrobeGear_{a}_m_*.asset")))[0] for a in alvo]
    print("peças de tronco com manga:", [os.path.basename(f) for f in fs])
    for f in fs:
        r = rodar(f)
        if r is None: print(os.path.basename(f), ": sem manga/tronco pela classe"); continue
        print(f"\n## {r['peça']} ({r['malha']}): {r['quadros']} quadros ({r['próprios']} do próprio .obj), tronco escondido {r['tronco escondido']} v, manga escondida {r['manga escondida']} v")
        print("| variante | estado | quadros | manga dentro (v) | prof. máx | visível máx | silhueta máx | roupa dentro da pele (v) | passa |")
        print("|---|---|---|---|---|---|---|---|---|")
        for nomeV, est in r["var"].items():
            for e, (n, p, v, s, npl, q) in est.items():
                ok = n == 0 and v <= LIM and s <= 10 and npl == 0
                print(f"| {nomeV} | {e} | {q} | {n} | {p*1000:.1f} mm | {v*1000:.1f} mm | {s:.1f} mm | {npl} | {'SIM' if ok else 'não'} |")
        for nomeV, dl in r["deltas"].items():
            ii = np.where(np.linalg.norm(dl, axis=1) > 1e-6)[0]
            with open(os.path.join(MED, f"tronco_roupa_{r['peça']}_{'a' if nomeV.startswith('(a) ') else 'ab'}.txt"), "w") as fo:
                for i in ii: fo.write(f"{i} {dl[i,0]:.6f} {dl[i,1]:.6f} {dl[i,2]:.6f}\n")
        sys.stdout.flush()
