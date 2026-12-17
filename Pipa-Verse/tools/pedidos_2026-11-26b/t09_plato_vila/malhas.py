# t09: lê Mesh de .asset do Unity em texto (um ou vários Mesh no mesmo arquivo) -> vértices, triângulos por submalha.
# Só canais float32 (format 0) da stream 0, como o malha.py do t05 (agentes_12-11).
import re, struct
import numpy as np

re_doc = re.compile(r'^--- !u!43 &(-?\d+)', re.M)

def _uma(s):
    nome = re.search(r'm_Name: (.*)', s).group(1).strip()
    idx = bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]*)', s).group(1))
    fmt = int(re.search(r'm_IndexFormat: (\d)', s).group(1))
    ind = np.frombuffer(idx, dtype='<u2' if fmt == 0 else '<u4').astype(np.int64)
    vd = s[s.find('m_VertexData:'):]
    n = int(re.search(r'm_VertexCount: (\d+)', vd).group(1))
    ch = re.findall(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)', vd)
    data = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)', vd).group(1))
    if n == 0:
        return dict(nome=nome, v=np.zeros((0, 3)), subs=[])
    stride = len(data) // n
    st, off, f, d = map(int, ch[0])
    raw = np.frombuffer(data, dtype=np.uint8).reshape(n, stride)
    v = raw[:, off:off + 12].copy().view('<f4').reshape(n, 3).astype(np.float64)
    subs = []
    for fb, ic, bv in re.findall(r'firstByte: (\d+)\s+indexCount: (\d+)\s+topology: \d+\s+baseVertex: (\d+)', s):
        a = int(fb) // (2 if fmt == 0 else 4); b = a + int(ic)
        subs.append((ind[a:b] + int(bv)).reshape(-1, 3))
    return dict(nome=nome, v=v, subs=subs)

def ler(caminho, so=None):
    """Devolve {fileID: malha}. so = conjunto de fileIDs (ou None = todas)."""
    s = open(caminho, encoding='utf-8').read()
    pos = [(m.start(), int(m.group(1))) for m in re_doc.finditer(s)]
    out = {}
    for i, (p, fid) in enumerate(pos):
        if so is not None and fid not in so: continue
        fim = pos[i + 1][0] if i + 1 < len(pos) else len(s)
        out[fid] = _uma(s[p:fim])
    return out
