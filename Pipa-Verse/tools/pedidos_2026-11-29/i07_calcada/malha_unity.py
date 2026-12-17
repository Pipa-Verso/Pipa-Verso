# Leitura/escrita de Mesh .asset do Unity (YAML, _typelessdata em hex) fora do Unity — T09/T10 de 26/11.
import re, numpy as np

def ler(caminho):
    txt = open(caminho, encoding="utf-8").read()
    ib = re.search(r"^  m_IndexBuffer: ([0-9a-f]*)$", txt, re.M).group(1)
    fmt = int(re.search(r"^  m_IndexFormat: (\d+)", txt, re.M).group(1))
    vd = re.search(r"^    _typelessdata: ([0-9a-f]*)$", txt, re.M).group(1)
    nv = int(re.search(r"^    m_VertexCount: (\d+)", txt, re.M).group(1))
    idx = np.frombuffer(bytes.fromhex(ib), dtype=np.uint16 if fmt == 0 else np.uint32).astype(np.int64)
    raw = np.frombuffer(bytes.fromhex(vd), dtype=np.uint8)
    stride = len(raw) // nv if nv else 0
    subs = []
    for m in re.finditer(r"  - serializedVersion: 2\n    firstByte: (\d+)\n    indexCount: (\d+)\n    topology: (\d+)\n    baseVertex: (\d+)\n    firstVertex: (\d+)\n    vertexCount: (\d+)", txt):
        subs.append(dict(firstByte=int(m.group(1)), indexCount=int(m.group(2)), baseVertex=int(m.group(4)),
                         firstVertex=int(m.group(5)), vertexCount=int(m.group(6))))
    pos = np.frombuffer(raw.tobytes(), dtype=np.float32).reshape(nv, stride // 4)[:, :3].copy() if nv else np.zeros((0,3),np.float32)
    return dict(txt=txt, idx=idx, fmt=fmt, pos=pos, nv=nv, stride=stride, subs=subs, raw=raw)

def ilhas(pos, tris):
    """Componentes conexas dos triângulos (vértices unidos por índice e por posição arredondada a 1 mm)."""
    chave = {}
    rep = np.empty(len(pos), dtype=np.int64)
    for i, p in enumerate(np.round(pos * 1000).astype(np.int64)):
        rep[i] = chave.setdefault((p[0], p[1], p[2]), i)
    pai = list(range(len(pos)))
    def ach(a):
        while pai[a] != a:
            pai[a] = pai[pai[a]]; a = pai[a]
        return a
    for t in tris:
        a, b, c = ach(rep[t[0]]), ach(rep[t[1]]), ach(rep[t[2]])
        pai[b] = a; pai[ach(c)] = a
    comp = {}
    for k, t in enumerate(tris):
        comp.setdefault(ach(rep[t[0]]), []).append(k)
    return list(comp.values())

def regravar_indices(m, novos_por_sub):
    """Regrava m_IndexBuffer e firstByte/indexCount de cada submalha (vértices ficam iguais)."""
    txt = m["txt"]; dt = np.uint16 if m["fmt"] == 0 else np.uint32; tam = 2 if m["fmt"] == 0 else 4
    partes = []; fb = 0; novos_subs = []
    for s, ind in zip(m["subs"], novos_por_sub):
        partes.append(np.asarray(ind, dtype=dt)); novos_subs.append((fb, len(ind))); fb += len(ind) * tam
    ib = b"".join(p.tobytes() for p in partes).hex()
    txt = re.sub(r"^  m_IndexBuffer: [0-9a-f]*$", lambda _: "  m_IndexBuffer: " + ib, txt, count=1, flags=re.M)
    it = iter(novos_subs)
    def troca(mm):
        fb_, n_ = next(it)
        return mm.group(0).replace("firstByte: %s\n    indexCount: %s" % (mm.group(1), mm.group(2)), "firstByte: %d\n    indexCount: %d" % (fb_, n_))
    txt = re.sub(r"  - serializedVersion: 2\n    firstByte: (\d+)\n    indexCount: (\d+)\n    topology", troca, txt, count=len(novos_subs))
    return txt
