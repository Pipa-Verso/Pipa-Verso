# P05: lê as posições de um .asset de malha Unity (YAML, _typelessdata) — só canais float32 do stream 0.
import re, numpy as np
FMT = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
def posicoes(caminho):
    tx = open(caminho, encoding="utf-8").read()
    nv = int(re.search(r"m_VertexCount: (\d+)", tx).group(1))
    ch = re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", tx)
    stride = 0
    for s, o, f, d in ch:
        if int(s) == 0 and int(d) > 0: stride = max(stride, int(o) + FMT[int(f)] * (int(d) & 15))
    hexd = re.search(r"_typelessdata: ([0-9a-f]+)", tx).group(1)
    raw = np.frombuffer(bytes.fromhex(hexd), np.uint8)[: nv * stride].reshape(nv, stride)
    return np.frombuffer(raw[:, :12].tobytes(), np.float32).reshape(nv, 3).astype(np.float64)
def biblioteca(caminho):
    "arquivo .asset com várias malhas: {fileID: (nome, posições)}"
    tx = open(caminho, encoding="utf-8").read(); out = {}
    for m in re.finditer(r"--- !u!43 &(-?\d+)\n(.*?)(?=\n--- !u!|\Z)", tx, re.S):
        b = m.group(2); nv = int(re.search(r"m_VertexCount: (\d+)", b).group(1))
        ch = re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", b); stride = 0
        for s, o, f, d in ch:
            if int(s) == 0 and int(d) > 0: stride = max(stride, int(o) + FMT[int(f)] * (int(d) & 15))
        hx = re.search(r"_typelessdata: ([0-9a-f]*)", b).group(1)
        raw = np.frombuffer(bytes.fromhex(hx), np.uint8)[: nv * stride].reshape(nv, stride)
        out[m.group(1)] = (re.search(r"m_Name: (.*)", b).group(1).strip(), np.frombuffer(raw[:, :12].tobytes(), np.float32).reshape(nv, 3).astype(np.float64))
    return out
def biblioteca_tri(caminho):
    "como biblioteca(), mas devolve também os triângulos: {fileID: (nome, posições, tris Nx3)}"
    tx = open(caminho, encoding="utf-8").read(); out = {}
    docs = re.finditer(r"--- !u!43 &(-?\d+)\n(.*?)(?=\n--- !u!|\Z)", tx, re.S)
    for m in docs:
        b = m.group(2); nv = int(re.search(r"m_VertexCount: (\d+)", b).group(1))
        ch = re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", b); stride = 0
        for s, o, f, d in ch:
            if int(s) == 0 and int(d) > 0: stride = max(stride, int(o) + FMT[int(f)] * (int(d) & 15))
        raw = np.frombuffer(bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]*)", b).group(1)), np.uint8)[: nv * stride].reshape(nv, stride)
        P = np.frombuffer(raw[:, :12].tobytes(), np.float32).reshape(nv, 3).astype(np.float64)
        fmt = int(re.search(r"m_IndexFormat: (\d+)", b).group(1)); ib = bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]*)", b).group(1))
        I = np.frombuffer(ib, np.uint32 if fmt == 1 else np.uint16).astype(np.int64)
        tris = []
        for sm in re.finditer(r"firstByte: (\d+)\n\s+indexCount: (\d+)\n\s+topology: (\d+)\n\s+baseVertex: (\d+)", b):
            fb, ic, tp, bv = map(int, sm.groups())
            if tp != 0: continue
            st = fb // (4 if fmt == 1 else 2); tris.append(I[st:st + ic].reshape(-1, 3) + bv)
        out[m.group(1)] = (re.search(r"m_Name: (.*)", b).group(1).strip(), P, np.vstack(tris) if tris else np.zeros((0, 3), int))
    return out
def dist_ponto_tri(p, A, B, C):
    "distância de p a cada triângulo (vetorizado, Ericson)"
    ab, ac, ap = B - A, C - A, p - A
    d1, d2 = (ab * ap).sum(1), (ac * ap).sum(1)
    bp = p - B; d3, d4 = (ab * bp).sum(1), (ac * bp).sum(1)
    cp = p - C; d5, d6 = (ab * cp).sum(1), (ac * cp).sum(1)
    va = d3 * d6 - d5 * d4; vb = d5 * d2 - d1 * d6; vc = d1 * d4 - d3 * d2
    den = va + vb + vc; den = np.where(np.abs(den) < 1e-12, 1e-12, den)
    v = vb / den; w = vc / den; Q = A + ab * v[:, None] + ac * w[:, None]
    # regiões de borda/vértice
    def seg(P0, P1):
        d = P1 - P0; t = np.clip(((p - P0) * d).sum(1) / np.maximum((d * d).sum(1), 1e-12), 0, 1); return P0 + d * t[:, None]
    fora = (v < 0) | (w < 0) | (v + w > 1)
    cand = np.stack([seg(A, B), seg(B, C), seg(A, C)])
    dc = np.linalg.norm(cand - p, axis=2).min(0)
    dq = np.linalg.norm(Q - p, axis=1)
    return np.where(fora, dc, np.minimum(dq, dc))
def ponto_mais_perto(p, A, B, C):
    "ponto da malha (triângulos A,B,C) mais perto de p e a distância"
    def seg(P0, P1):
        d = P1 - P0; t = np.clip(((p - P0) * d).sum(1) / np.maximum((d * d).sum(1), 1e-12), 0, 1); return P0 + d * t[:, None]
    n = np.cross(B - A, C - A); nn = np.linalg.norm(n, axis=1); n = n / np.maximum(nn, 1e-12)[:, None]
    Q = p - n * ((p - A) * n).sum(1)[:, None]
    # dentro do triângulo?
    def lado(X, Y): return (np.cross(Y - X, Q - X) * n).sum(1) >= -1e-9
    dentro = lado(A, B) & lado(B, C) & lado(C, A) & (nn > 1e-10)
    cands = [np.where(dentro[:, None], Q, np.inf), seg(A, B), seg(B, C), seg(C, A)]
    best = None; bd = np.full(len(A), np.inf)
    for X in cands:
        d = np.linalg.norm(X - p, axis=1); d = np.where(np.isfinite(d), d, np.inf)
        m = d < bd; bd = np.where(m, d, bd); best = X if best is None else np.where(m[:, None], X, best)
    i = int(bd.argmin()); return best[i], float(bd[i])
