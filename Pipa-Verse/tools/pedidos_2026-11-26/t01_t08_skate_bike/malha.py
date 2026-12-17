# Lê uma malha .asset do Unity (YAML, vértices em hex) fora do Unity: posição (stride 48: pos3 nrm3 tan4 uv2).
import re, struct, sys, collections
def ler(caminho, stride=48):
    t = open(caminho, encoding="utf-8", errors="replace").read()
    ib = bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]*)", t).group(1))
    fmt = int(re.search(r"m_IndexFormat: (\d)", t).group(1))
    idx = struct.unpack("<%d%s" % (len(ib) // (2 if fmt == 0 else 4), "H" if fmt == 0 else "I"), ib)
    vd = bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]*)", t).group(1))
    n = int(re.search(r"m_VertexCount: (\d+)", t).group(1)); stride = len(vd) // n
    P = [struct.unpack_from("<3f", vd, i * stride) for i in range(n)]
    N = [struct.unpack_from("<3f", vd, i * stride + 12) for i in range(n)] if stride >= 24 else [(0,1,0)] * n
    return P, N, idx
if __name__ == "__main__":
    P, N, idx = ler(sys.argv[1])
    ys = collections.Counter(round(p[1], 3) for p in P); print("alturas y:", ys.most_common(8))
    ny = collections.Counter(round(n[1], 2) for n in N); print("normal.y:", ny.most_common(8))
    tris = [idx[i:i+3] for i in range(0, len(idx) - 2, 3)]
    def nrm(t):
        a, b, c = (P[k] for k in t); u = [b[i]-a[i] for i in range(3)]; v = [c[i]-a[i] for i in range(3)]
        x = (u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0]); l = sum(q*q for q in x) ** .5 or 1
        return tuple(q / l for q in x)
    fn = collections.Counter(round(nrm(t)[1], 2) for t in tris); print("normal.y das faces:", fn.most_common(8))
    xs = [p[0] for p in P]; zs = [p[2] for p in P]; print("x", min(xs), max(xs), "z", min(zs), max(zs), "tris", len(tris))
