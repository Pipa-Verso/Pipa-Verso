import re, struct, numpy as np, pickle, sys
TAM = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
t = open(sys.argv[1], encoding="utf-8", errors="replace").read()
out = {}; fids = {}
for b in re.split(r"\n--- !u!", t):
    if "m_VertexData" not in b: continue
    fid = re.match(r"(?:%YAML.*?\n.*?\n--- !u!)?43 &(-?\d+)", b, re.S)
    nome = re.search(r"m_Name: (.*)", b).group(1).strip()
    vc = int(re.search(r"m_VertexCount: (\d+)", b).group(1))
    ch = re.findall(r"- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", b)
    data = bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]*)", b).group(1))
    stride = sum(TAM[int(f)] * (int(d) & 0xF) for s, o, f, d in ch if int(s) == 0)
    o0 = int(ch[0][1])
    arr = np.frombuffer(data[:vc*stride], dtype=np.uint8).reshape(vc, stride)
    pos = arr[:, o0:o0+12].copy().view(np.float32).reshape(vc, 3).astype(float)
    ib = bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]*)", b).group(1))
    fm = re.search(r"m_IndexFormat: (\d)", b); fmt = int(fm.group(1)) if fm else 0
    idx = np.frombuffer(ib, dtype=np.uint32 if fmt == 1 else np.uint16).astype(np.int64)
    subs = [(int(a), int(c), int(bv)) for a, c, bv in re.findall(r"firstByte: (\d+)\s+indexCount: (\d+)\s+topology: \d+\s+baseVertex: (\d+)", b)]
    tris = []
    for fb, ic, bv in subs:
        st = fb // (4 if fmt == 1 else 2); tris.append(idx[st:st+ic].reshape(-1, 3) + bv)
    fidm = re.match(r"43 &(-?\d+)", b) or re.search(r"43 &(-?\d+)", b[:200]); out[nome] = (pos, tris); fids[fidm.group(1) if fidm else nome] = nome
pickle.dump((out,fids), open(sys.argv[2], "wb"))
print(len(out))
