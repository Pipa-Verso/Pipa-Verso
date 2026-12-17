# Item 15: le o FBX binario (so leitura) e diz que Model usa que Material (Connections).
import struct, zlib, sys
F = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Environment\SkateParks\PISTA_SkateReelo\Models\SM_Pista_PISTA_SkateReelo.fbx"
d = open(F,'rb').read(); ver = struct.unpack('<I', d[23:27])[0]; big = ver >= 7500
def prop(p):
    t = chr(d[p]); p += 1
    sz = {'Y':2,'C':1,'I':4,'F':4,'D':8,'L':8}
    if t in sz:
        fmt = {'Y':'<h','C':'<B','I':'<i','F':'<f','D':'<d','L':'<q'}[t]; return struct.unpack(fmt, d[p:p+sz[t]])[0], p+sz[t]
    if t in 'SR':
        n = struct.unpack('<I', d[p:p+4])[0]; return d[p+4:p+4+n], p+4+n
    n, enc, cl = struct.unpack('<III', d[p:p+12]); p += 12
    raw = d[p:p+cl]; return ('arr', t, n), p+cl
def node(p):
    if big: end, np_, pl = struct.unpack('<QQQ', d[p:p+24]); p += 24
    else: end, np_, pl = struct.unpack('<III', d[p:p+12]); p += 12
    if end == 0: return None, p
    nl = d[p]; name = d[p+1:p+1+nl].decode(); p += 1+nl
    props = []
    for _ in range(np_): v, p = prop(p); props.append(v)
    kids = []
    while p < end:
        k, p = node(p)
        if k is None: break
        kids.append(k)
    return (name, props, kids), end
p = 27; top = []
while p < len(d) - 200:
    n, p = node(p)
    if n is None: break
    top.append(n)
objs = {}; conns = []
for n in top:
    if n[0] == 'Objects':
        for o in n[2]: objs[o[1][0]] = (o[0], o[1][1].split(b'\x00')[0].decode('utf-8','replace'), o[1][2] if len(o[1])>2 else b'')
    if n[0] == 'Connections':
        for c in n[2]: conns.append((c[1][1], c[1][2]))
par = {}
for a, b in conns: par.setdefault(b, []).append(a)
for i, (k, nm, sub) in objs.items():
    if k == 'Model':
        filhos = [objs[a] for a in par.get(i, []) if a in objs]
        mats = [x[1] for x in filhos if x[0] == 'Material']; geos = [x[1] for x in filhos if x[0] == 'Geometry']
        pai = [objs[b][1] for a, b in conns if a == i and b in objs]
        print('Model', nm, 'pai=', pai, 'geo=', geos, 'mats=', mats)
