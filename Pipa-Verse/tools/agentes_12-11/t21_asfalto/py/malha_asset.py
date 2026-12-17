# t21: lê malha .asset (YAML Unity, texto) -> vértices (posição) e triângulos por submalha
import re, struct
def ler(p):
    s = open(p, encoding="utf-8", errors="replace").read()
    subs = []
    for m in re.finditer(r"firstByte: (\d+)\s+indexCount: (\d+)\s+topology: (\d+)\s+baseVertex: (\d+)", s):
        subs.append(tuple(int(x) for x in m.groups()))
    fmt = int(re.search(r"m_IndexFormat: (\d)", s).group(1))
    ib = bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]*)", s).group(1))
    vd = s[s.index("m_VertexData:"):]
    nv = int(re.search(r"m_VertexCount: (\d+)", vd).group(1))
    ch = [tuple(int(x) for x in m.groups()) for m in re.finditer(r"- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", vd)]
    stride = 0
    for st, off, f, d in ch:
        if st == 0 and d: stride = max(stride, off + d * {0:4,1:2,2:1,3:1,4:2,5:2,6:1,7:1,8:2,9:2,10:4,11:4}.get(f,4))
    data = bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]*)", vd).group(1))
    pos = [struct.unpack_from("<3f", data, i * stride) for i in range(nv)]
    w = 4 if fmt == 1 else 2; c = "I" if fmt == 1 else "H"
    tris = []
    for fb, ic, top, bv in subs:
        idx = struct.unpack_from("<%d%s" % (ic, c), ib, fb); tris.append([(idx[k]+bv, idx[k+1]+bv, idx[k+2]+bv) for k in range(0, ic - 2, 3)])
    return pos, tris
