# Lê uma Mesh de um .asset do Unity (YAML), escolhendo o bloco pelo fileID quando o arquivo tem várias malhas.
import re, numpy as np
def bloco(caminho, fid):
    txt = open(caminho, encoding="utf-8", errors="replace").read()
    partes = re.split(r"\n--- !u!(\d+) &(-?\d+)[^\n]*\n", "\n" + txt)
    blocos = {partes[i+1]: partes[i+2] for i in range(1, len(partes)-2, 3) if partes[i] == "43"}
    if str(fid) in blocos: return blocos[str(fid)]
    if len(blocos) == 1: return list(blocos.values())[0]
    return None
def ler(caminho, fid):
    t = bloco(caminho, fid)
    if t is None: return None
    ib = re.search(r"^  m_IndexBuffer: ([0-9a-f]*)$", t, re.M).group(1)
    fmt = int(re.search(r"^  m_IndexFormat: (\d+)", t, re.M).group(1))
    vd = re.search(r"^    _typelessdata: ([0-9a-f]*)$", t, re.M).group(1)
    nv = int(re.search(r"^    m_VertexCount: (\d+)", t, re.M).group(1))
    idx = np.frombuffer(bytes.fromhex(ib), dtype=np.uint16 if fmt == 0 else np.uint32).astype(np.int64)
    raw = np.frombuffer(bytes.fromhex(vd), dtype=np.uint8)
    if nv == 0: return dict(pos=np.zeros((0,3)), tri=np.zeros((0,3), int), subs=[])
    stride = len(raw) // nv
    # posição = 3 floats do canal 0 (stream 0); assume posição no início do vértice do stream 0
    ch = re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", t)
    s0 = [c for c in ch if c[0] == "0"]; stride0 = 0
    for c in s0:
        dim = int(c[3]) & 0xF; fm = int(c[2]); sz = {0:4, 1:2, 2:1, 3:1, 4:2, 5:2, 6:1, 7:1, 8:2, 9:2, 10:4, 11:4}.get(fm, 4)
        stride0 = max(stride0, int(c[1]) + dim*sz)
    if stride0 == 0: stride0 = stride
    pos = np.frombuffer(raw[:nv*stride0].tobytes(), dtype=np.uint8).reshape(nv, stride0)[:, :12].copy().view(np.float32).reshape(nv, 3).astype(np.float64)
    tam = 2 if fmt == 0 else 4; tris = []; subs = []
    for m in re.finditer(r"  - serializedVersion: 2\n    firstByte: (\d+)\n    indexCount: (\d+)\n    topology: (\d+)\n    baseVertex: (\d+)", t):
        fb, ic, bv = int(m.group(1)), int(m.group(2)), int(m.group(4))
        tr = idx[fb//tam: fb//tam + ic].reshape(-1, 3) + bv; tris.append(tr); subs.append(len(tr))
    tri = np.concatenate(tris) if tris else np.zeros((0,3), int)
    return dict(pos=pos, tri=tri, subs=subs)
