# Lê um FBX binário (sem SDK) e diz, por malha, se é fechada (toda aresta em exatamente 2 faces) — o teste "dentro" por paridade de raios só vale em malha fechada.
import sys, struct, zlib, collections
import numpy as np
data = open(sys.argv[1], 'rb').read()
ver = struct.unpack('<I', data[23:27])[0]; big = ver >= 7500
def rd_node(off):
    if big: end, nprops, plen = struct.unpack('<QQQ', data[off:off+24]); off += 24
    else: end, nprops, plen = struct.unpack('<III', data[off:off+12]); off += 12
    nl = data[off]; name = data[off+1:off+1+nl].decode('latin1'); off += 1 + nl
    if end == 0: return None, off
    props = []; p = off
    for _ in range(nprops):
        t = chr(data[p]); p += 1
        if t in 'YCILFD':
            fmt = {'Y':'<h','C':'<?','I':'<i','L':'<q','F':'<f','D':'<d'}[t]; sz = struct.calcsize(fmt)
            props.append(struct.unpack(fmt, data[p:p+sz])[0]); p += sz
        elif t in 'fdlib':
            n, enc, cl = struct.unpack('<III', data[p:p+12]); p += 12; raw = data[p:p+cl]; p += cl
            if enc == 1: raw = zlib.decompress(raw)
            dt = {'f':'<f4','d':'<f8','l':'<i8','i':'<i4','b':'<u1'}[t]; props.append(np.frombuffer(raw, dtype=dt))
        elif t in 'SR':
            n = struct.unpack('<I', data[p:p+4])[0]; p += 4; props.append(data[p:p+n]); p += n
    p = off + plen; kids = []
    while p < end:
        k, p2 = rd_node(p)
        if k is None: p = p2; break
        kids.append(k); p = p2
    return (name, props, kids), end
off = 27; top = []
while off < len(data) - 200:
    n, off2 = rd_node(off)
    if n is None: break
    top.append(n); off = off2
objs = [n for n in top if n[0] == 'Objects'][0]
geos = {}; models = {}
for n in objs[2]:
    if n[0] == 'Geometry':
        d = {k[0]: k[1][0] for k in n[2] if k[1]}
        geos[n[1][0]] = (n[1][1].split(b'\x00')[0].decode('latin1'), d.get('Vertices'), d.get('PolygonVertexIndex'))
    if n[0] == 'Model': models[n[1][0]] = n[1][1].split(b'\x00')[0].decode('latin1')
conns = [n for n in top if n[0] == 'Connections'][0]
g2m = {}
for c in conns[2]:
    if c[1][0] == b'OO' and c[1][1] in geos and c[1][2] in models: g2m[c[1][1]] = models[c[1][2]]
for gid, (gn, V, I) in geos.items():
    if V is None or I is None: continue
    V = V.reshape(-1, 3); faces = []; cur = []
    for x in I:
        if x < 0: cur.append(-x - 1); faces.append(cur); cur = []
        else: cur.append(x)
    # solda vértices na mesma posição (o FBX duplica nas costuras de UV)
    key = np.round(V / 1e-5).astype(np.int64); _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel()
    E = collections.Counter()
    for f in faces:
        f = [inv[i] for i in f]
        for a, b in zip(f, f[1:] + f[:1]):
            if a != b: E[(min(a, b), max(a, b))] += 1
    borda = sum(1 for v in E.values() if v == 1); mais = sum(1 for v in E.values() if v > 2)
    print(f"{g2m.get(gid, gn):22s} v={len(V):5d} f={len(faces):5d} arestas={len(E):5d} BORDA(1 face)={borda:4d} >2 faces={mais:3d} -> {'FECHADA' if borda == 0 and mais == 0 else 'ABERTA'}")
