# 25/11/2026 (P04 SENTAR): juiz FORA do Unity dos despejos sentado_<tag>_*.json (p04_dump_sentado.cs: malha real do corpo P/R, malha do assento A/AT).
# Uso: python -I juiz.py <pasta medidas> <tag> [<tag2> ...]
# Por despejo: pose real (centro do quadril -> centro das coxas, contra a vertical), pelve x tampo (mm) e vértices DENTRO do assento por região.
# "Dentro" vale em casca aberta e em sólido fechado (o assento da cadeira de plástico só tem faces de cima: 0,219 m2 para cima, 0 para baixo):
#   (a) parte fechada: cascas acima do ponto (com sinal) > 0 E existe face do assento abaixo do ponto na mesma vertical;
#   (b) casca aberta: o ponto está até CASCA mm abaixo de uma face horizontal e não há nenhuma face abaixo dele.
# O teste antigo (só cascas acima) contava como dentro tudo o que fica embaixo do tampo (pés e canelas).
import glob, io, json, os, sys, collections
import numpy as np

CASCA = 0.030


def carregar(f):
    d = json.load(io.open(f, encoding="utf-8-sig"))
    P = np.array(d["P"], float).reshape(-1, 3)
    A = np.array(d["A"], float).reshape(-1, 3)
    AT = np.array(d["AT"], int).reshape(-1, 3)
    return d, P, np.array(d["R"]), A, AT


def julgar(P, A, AT):
    a, b, c = A[AT[:, 0]], A[AT[:, 1]], A[AT[:, 2]]
    n = np.cross(b - a, c - a)
    nm = np.linalg.norm(n, axis=1)
    vol = np.einsum("ij,ij->", a, np.cross(b, c))
    s = np.sign(n[:, 1]) * (1 if vol >= 0 else -1)
    k = np.abs(n[:, 1]) > 1e-10
    a, b, c, s, hz = a[k], b[k], c[k], s[k], (np.abs(n[:, 1]) > 0.7 * np.maximum(nm, 1e-12))[k]
    mn = np.minimum(np.minimum(a, b), c)
    mx = np.maximum(np.maximum(a, b), c)
    dentro = np.zeros(len(P), bool)
    lo, hi = A.min(0) - 0.01, A.max(0) + 0.01
    for i in np.where((P[:, 0] >= lo[0]) & (P[:, 0] <= hi[0]) & (P[:, 2] >= lo[2]) & (P[:, 2] <= hi[2]) & (P[:, 1] <= hi[1]))[0]:
        p = P[i]
        m = (mn[:, 0] <= p[0]) & (mx[:, 0] >= p[0]) & (mn[:, 2] <= p[2]) & (mx[:, 2] >= p[2])
        if not m.any():
            continue
        aa, bb, cc, ss, hh = a[m], b[m], c[m], s[m], hz[m]
        d = (bb[:, 2] - cc[:, 2]) * (aa[:, 0] - cc[:, 0]) + (cc[:, 0] - bb[:, 0]) * (aa[:, 2] - cc[:, 2])
        ok = np.abs(d) > 1e-12
        aa, bb, cc, ss, hh, d = aa[ok], bb[ok], cc[ok], ss[ok], hh[ok], d[ok]
        l1 = ((bb[:, 2] - cc[:, 2]) * (p[0] - cc[:, 0]) + (cc[:, 0] - bb[:, 0]) * (p[2] - cc[:, 2])) / d
        l2 = ((cc[:, 2] - aa[:, 2]) * (p[0] - cc[:, 0]) + (aa[:, 0] - cc[:, 0]) * (p[2] - cc[:, 2])) / d
        h = (l1 >= 0) & (l2 >= 0) & (1 - l1 - l2 >= 0)
        if not h.any():
            continue
        yc = l1[h] * aa[h, 1] + l2[h] * bb[h, 1] + (1 - l1[h] - l2[h]) * cc[h, 1]
        acima = yc > p[1]
        tem_abaixo = (~acima).any()
        if tem_abaixo:
            dentro[i] = round(ss[h][acima].sum()) > 0
        else:
            dentro[i] = (acima & hh[h] & (yc - p[1] <= CASCA)).any()
    return dentro


def tampo(A, AT):
    a, b, c = A[AT[:, 0]], A[AT[:, 1]], A[AT[:, 2]]
    n = np.cross(b - a, c - a)
    ar = 0.5 * np.linalg.norm(n, axis=1)
    hz = np.abs(n[:, 1]) > 0.7 * np.maximum(2 * ar, 1e-12)
    cy = (a[:, 1] + b[:, 1] + c[:, 1]) / 3
    y0, h = A[:, 1].min(), A[:, 1].max() - A[:, 1].min()
    hist = collections.Counter()
    for y, w, u in zip(cy, ar, hz):
        if u and 0.35 * h <= y - y0 <= 0.55 * h:
            hist[round((y - y0) / 0.01)] += w
    if not hist:
        return None
    ya = y0 + max(hist.items(), key=lambda kv: (kv[1], kv[0]))[0] * 0.01
    k = hz & (np.abs(cy - ya) <= 0.04)
    return a[k], b[k], c[k]


def pelve_mm(P, R, tri):
    a, b, c = tri
    mn = np.minimum(np.minimum(a, b), c)
    mx = np.maximum(np.maximum(a, b), c)
    menor, n = np.inf, 0
    for p in P[(R == "quadril") | (R == "coxa")]:
        m = (mn[:, 0] <= p[0]) & (mx[:, 0] >= p[0]) & (mn[:, 2] <= p[2]) & (mx[:, 2] >= p[2])
        if not m.any():
            continue
        aa, bb, cc = a[m], b[m], c[m]
        d = (bb[:, 2] - cc[:, 2]) * (aa[:, 0] - cc[:, 0]) + (cc[:, 0] - bb[:, 0]) * (aa[:, 2] - cc[:, 2])
        ok = np.abs(d) > 1e-12
        aa, bb, cc, d = aa[ok], bb[ok], cc[ok], d[ok]
        l1 = ((bb[:, 2] - cc[:, 2]) * (p[0] - cc[:, 0]) + (cc[:, 0] - bb[:, 0]) * (p[2] - cc[:, 2])) / d
        l2 = ((cc[:, 2] - aa[:, 2]) * (p[0] - cc[:, 0]) + (aa[:, 0] - cc[:, 0]) * (p[2] - cc[:, 2])) / d
        h = (l1 >= 0) & (l2 >= 0) & (1 - l1 - l2 >= 0)
        if not h.any():
            continue
        topo = (l1[h] * aa[h, 1] + l2[h] * bb[h, 1] + (1 - l1[h] - l2[h]) * cc[h, 1]).max()
        n += 1
        menor = min(menor, p[1] - topo)
    return (menor * 1000 if n else float("nan")), n


def coxa_graus(P, R):
    # do centro dos vértices do quadril ao centro dos vértices das coxas, contra a vertical para baixo: ~15 de pé, ~90 sentado
    # (o eixo principal das coxas não serve: as duas coxas afastadas dão um eixo lateral, "horizontal", mesmo de pé)
    q, v = P[R == "quadril"], P[R == "coxa"]
    if len(v) < 20 or len(q) < 20:
        return float("nan")
    d = v.mean(0) - q.mean(0)
    return float(np.degrees(np.arctan2(np.hypot(d[0], d[2]), -d[1])))


if __name__ == "__main__":
    pasta = sys.argv[1]
    for tag in sys.argv[2:]:
        for f in sorted(glob.glob(os.path.join(pasta, "sentado_" + tag + "*.json")), key=os.path.getmtime):
            d, P, R, A, AT = carregar(f)
            nome = os.path.basename(f)[8:-5]
            if len(A) == 0 or len(P) == 0:
                print(f"{nome} | SEM MALHA do {'assento' if len(A) == 0 else 'corpo'}")
                continue
            cx = coxa_graus(P, R)
            tri = tampo(A, AT)
            pm, npel = pelve_mm(P, R, tri) if tri is not None else (float("nan"), 0)
            din = julgar(P, A, AT)
            reg = {str(k): int(v) for k, v in collections.Counter(R[din]).items()}
            pose = "SENTADO" if cx >= 55 else "DE PE"
            ok = pose == "SENTADO" and din.sum() == 0 and 0 <= pm <= 8
            print(f"{nome} | fase {d.get('fase', '?')} clipe {d.get('clipe')} | coxa {cx:.0f} graus ({pose}) | pelve {pm:+.1f} mm ({npel} vert sobre o tampo) | DENTRO {int(din.sum())} {reg} | {'PASSA' if ok else 'FALHA'}")
