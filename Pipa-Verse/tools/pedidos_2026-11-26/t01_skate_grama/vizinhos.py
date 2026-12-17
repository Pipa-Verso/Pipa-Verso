# T01: colisores da ReeloCity.unity cuja caixa (mundo) cobre a área do Gramado_campo e passa da altura do tampo (0,04).
# Lê a cena YAML e as malhas .asset (localAABB por fileID), compõe as transformações (posição, rotação, escala).
import re, sys, os, glob, math
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t01_t08_skate_bike")
from ler_cena import docs, go, nome, caminho, trgo, tr
A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
if __name__ == "__main__":
    X0, X1, Z0, Z1 = float(sys.argv[1]), float(sys.argv[2]), float(sys.argv[3]), float(sys.argv[4])
    YMIN = float(sys.argv[5]) if len(sys.argv) > 5 else 0.045
guids = {}
for m in glob.glob(os.path.join(A, "PipaVerse", "Cenario", "**", "*.asset.meta"), recursive=True) + glob.glob(os.path.join(A, "PipaVerse", "Gerado", "ColisorSo", "*.asset.meta")):
    g = re.search(r"guid: (\w+)", open(m, encoding="utf-8", errors="replace").read(1000))
    if g: guids[g.group(1)] = m[:-5]
porguid = {}
def caixa(guid, fid):
    if guid not in porguid:
        d = {}; p = guids.get(guid)
        if p:
            t = open(p, encoding="utf-8", errors="replace").read()
            for mm in re.finditer(r"--- !u!43 &(-?\d+)", t):
                nm = re.search(r"m_Name: ([^\n]*)", t[mm.end():mm.end() + 600]); k = t.find("m_LocalAABB:", mm.end())
                c = re.match(r"m_LocalAABB:\s*\n\s*m_Center: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}\s*\n\s*m_Extent: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}", t[k:k + 300])
                if c: v = [float(q) for q in c.groups()]; d[mm.group(1)] = (v[:3], v[3:], nm.group(1) if nm else "?")
        porguid[guid] = d
    return porguid[guid].get(fid)
def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw*bx+ax*bw+ay*bz-az*by, aw*by-ax*bz+ay*bw+az*bx, aw*bz+ax*by-ay*bx+az*bw, aw*bw-ax*bx-ay*by-az*bz)
def qrot(q, v):
    x, y, z, w = q; vx, vy, vz = v
    tx = 2*(y*vz - z*vy); ty = 2*(z*vx - x*vz); tz = 2*(x*vy - y*vx)
    return (vx + w*tx + y*tz - z*ty, vy + w*ty + z*tx - x*tz, vz + w*tz + x*ty - y*tx)
def V(s): return [float(q) for q in re.findall(r"[-\d.e]+", s)]
def mundo(g):
    cad = []; t = trgo.get(g)
    while t and t != "0" and t in tr:
        b = docs[t][1]
        if "m_LocalPosition" not in b: break
        p = V(re.search(r"m_LocalPosition: ([^\n]*)", b).group(1)); q = V(re.search(r"m_LocalRotation: ([^\n]*)", b).group(1)); s = V(re.search(r"m_LocalScale: ([^\n]*)", b).group(1))
        cad.append((p, q, s)); t = tr[t][1]
    def ponto(v):
        for p, q, s in cad:
            v = qrot(q, (v[0]*s[0], v[1]*s[1], v[2]*s[2])); v = (v[0]+p[0], v[1]+p[1], v[2]+p[2])
        return v
    return ponto
def varrer():
    for fid, (cls, b) in docs.items():
        if cls not in (64, 65): continue
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)", b); g = g.group(1) if g else None
        if g not in go: continue
        if re.search(r"m_Enabled: 0", b) or re.search(r"m_IsTrigger: 1", b): continue
        ml = re.search(r"m_Layer: (\d+)", go[g]); lay = ml.group(1) if ml else "?"
        if re.search(r"m_IsActive: 0", go[g]): continue
        if cls == 64:
            mm = re.search(r"m_Mesh: \{fileID: (-?\d+), guid: (\w+)", b)
            if not mm: continue
            r = caixa(mm.group(2), mm.group(1))
            if r is None: continue
            c, e, nm = r
        else:
            c = V(re.search(r"m_Center: ([^\n]*)", b).group(1)); e = [q/2 for q in V(re.search(r"m_Size: ([^\n]*)", b).group(1))]; nm = "Box"
        f = mundo(g)
        try: pts = [f((c[0]+sx*e[0], c[1]+sy*e[1], c[2]+sz*e[2])) for sx in (-1,1) for sy in (-1,1) for sz in (-1,1)]
        except Exception: continue
        xs = [p[0] for p in pts]; ys = [p[1] for p in pts]; zs = [p[2] for p in pts]
        if max(xs) < X0 or min(xs) > X1 or max(zs) < Z0 or min(zs) > Z1: continue
        if max(ys) < YMIN or min(ys) > 3.0: continue
        print("%s layer=%s malha=%s  x %.1f..%.1f  y %.3f..%.3f  z %.1f..%.1f | %s" % ("Mesh" if cls == 64 else "Box", lay, nm, min(xs), max(xs), min(ys), max(ys), min(zs), max(zs), caminho(g)))

if __name__ == '__main__': varrer()
