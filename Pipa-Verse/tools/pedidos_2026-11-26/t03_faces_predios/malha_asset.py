# Lê malhas (Mesh, !u!43) de .asset YAML do Unity: posições e índices por submalha. Só leitura.
import re, struct, numpy as np
TAM = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
_indice = {}   # caminho -> {fileID: (ini, fim)}
_txt = {}

def _abrir(caminho):
    if caminho not in _txt:
        t = open(caminho, encoding="utf-8", errors="replace").read()
        _txt[caminho] = t
        heads = list(re.finditer(r"^--- !u!(\d+) &(-?\d+)", t, re.M))
        idx = {}
        for i, h in enumerate(heads):
            if h.group(1) == "43":
                idx[int(h.group(2))] = (h.end(), heads[i+1].start() if i+1 < len(heads) else len(t))
        _indice[caminho] = idx
    return _txt[caminho], _indice[caminho]

def ids(caminho):
    return list(_abrir(caminho)[1].keys())

def ler(caminho, fid):
    """-> dict(nome, pos (N,3) float, subs=[(tri (M,3) int)], ) ou None"""
    t, idx = _abrir(caminho)
    if fid not in idx:
        if len(idx) == 1: fid = next(iter(idx))
        else: return None
    a, b = idx[fid]
    c = t[a:b]
    nome = re.search(r"m_Name: (.*)", c).group(1).strip()
    fmt_idx = int(re.search(r"m_IndexFormat: (\d)", c).group(1))
    ib = bytes.fromhex(re.search(r"m_IndexBuffer: ?([0-9a-f]*)", c).group(1))
    ind = np.frombuffer(ib, dtype=np.uint32 if fmt_idx else np.uint16).astype(np.int64)
    vd = c[c.index("m_VertexData:"):]
    nv = int(re.search(r"m_VertexCount: (\d+)", vd).group(1))
    chans = re.findall(r"- stream: (\d+)\s*\n\s*offset: (\d+)\s*\n\s*format: (\d+)\s*\n\s*dimension: (\d+)", vd)
    chans = [tuple(int(x) for x in ch) for ch in chans]
    data = bytes.fromhex(re.search(r"_typelessdata: ?([0-9a-f]*)", vd).group(1))
    # tamanho de cada stream
    strides = {}
    for s, o, f, d in chans:
        if d: strides[s] = max(strides.get(s, 0), o + TAM[f] * (d & 0xF))
    base = 0; bases = {}
    for s in sorted(strides):
        bases[s] = base
        base += strides[s] * nv
        base = (base + 15) // 16 * 16
    s, o, f, d = chans[0]
    assert f == 0 and (d & 0xF) == 3, (nome, chans[0])
    raw = np.frombuffer(data, dtype=np.uint8, count=strides[s] * nv, offset=bases[s]).reshape(nv, strides[s])
    pos = raw[:, o:o+12].copy().view(np.float32).reshape(nv, 3).astype(np.float64)
    subs = []
    for m in re.finditer(r"firstByte: (\d+)\s*\n\s*indexCount: (\d+)\s*\n\s*topology: (\d+)\s*\n\s*baseVertex: (\d+)", c):
        fb, ic, top, bv = (int(x) for x in m.groups())
        k = fb // (4 if fmt_idx else 2)
        if top != 0: subs.append(np.zeros((0, 3), np.int64)); continue
        subs.append(ind[k:k+ic].reshape(-1, 3) + bv)
    return dict(nome=nome, pos=pos, subs=subs)
