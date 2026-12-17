# t21 (12/11/2026, SÓ LEITURA, do disco): o que fica por cima do asfalto da MalhaViaria na ReeloCity.unity
import re, os, glob, sys, json, numpy as np
sys.path.insert(0, os.path.dirname(__file__)); import malha_asset as MA
A = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets"; CENA = A + "/PipaVerse/Cenas/ReeloCity.unity"
g2p = {}
for m in glob.glob(A + "/PipaVerse/**/*.asset.meta", recursive=True) + glob.glob(A + "/**/*.mat.meta", recursive=True):
    try: g2p[re.search(r"guid: (\w+)", open(m, encoding="utf-8").read()).group(1)] = m[:-5]
    except Exception: pass
docs = {}; cur = None; buf = []
for line in open(CENA, encoding="utf-8", errors="replace"):
    if line.startswith("--- !u!"):
        if cur: docs[cur[1]] = (cur[0], "".join(buf))
        mm = re.match(r"--- !u!(\d+) &(-?\d+)", line); cur = (int(mm.group(1)), mm.group(2)); buf = []
    else: buf.append(line)
docs[cur[1]] = (cur[0], "".join(buf))
name = {}; trg = {}; par = {}; ident = {}
for f, (t, s) in docs.items():
    if t == 1:
        mm_ = re.search(r"m_Name: (.*)", s); name[f] = mm_.group(1).strip() if mm_ else "?"
    elif t == 4:
        if "m_LocalPosition" not in s or "m_GameObject" not in s: continue
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)", s).group(1); trg[g] = f
        mf_ = re.search(r"m_Father: \{fileID: (-?\d+)", s); par[f] = mf_.group(1) if mf_ else "0"
        lp = re.search(r"m_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}", s); lr = re.search(r"m_LocalRotation: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}", s); ls = re.search(r"m_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}", s)
        ok = all(abs(float(v)) < 1e-4 for v in lp.groups()) and all(abs(float(v)) < 1e-4 for v in lr.groups()[:3]) and all(abs(float(v) - 1) < 1e-4 for v in ls.groups())
        ident[f] = (ok, lp.groups())
gtr = {v: k for k, v in trg.items()}
def cam(tr):
    s = []; ok = True
    while tr and tr != "0":
        s.append(name.get(gtr.get(tr), "?")); ok = ok and ident.get(tr, (False,))[0]; tr = par.get(tr, "0")
    return "/".join(reversed(s)), ok
mesh_of = {}
for f, (t, s) in docs.items():
    if t == 33:
        if "m_GameObject" not in s: continue
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)", s).group(1); mm = re.search(r"m_Mesh: \{fileID: (-?\d+)(?:, guid: (\w+))?", s)
        if mm and mm.group(2): mesh_of[g] = g2p.get(mm.group(2))
rends = []
for f, (t, s) in docs.items():
    if t != 23 or "m_GameObject" not in s: continue
    g = re.search(r"m_GameObject: \{fileID: (-?\d+)", s).group(1)
    mats = [os.path.basename(g2p.get(x, "?")).replace(".mat", "") for x in re.findall(r"- \{fileID: \d+, guid: (\w+)", s.split("m_Materials:")[1].split("m_StaticBatchInfo")[0])] if "m_Materials:" in s else []
    en = re.search(r"m_Enabled: (\d)", s).group(1)
    c, ok = cam(trg.get(g))
    ma_ = re.search(r"m_IsActive: (\d)", docs[g][1]) if g in docs else None; act = ma_.group(1) if ma_ else "?"
    rends.append(dict(cam=c, ok=ok, mesh=mesh_of.get(g), mats=mats, en=en, act=act, go=g))
X0, Z0, P, NX, NZ = -300.0, -280.0, 0.5, 2800, 1900
def rast(pos, tris, cb, sóCima=True):
    for (a, b, c) in tris:
        A_, B_, C_ = pos[a], pos[b], pos[c]
        ny = (B_[2]-A_[2])*(C_[0]-A_[0]) - (B_[0]-A_[0])*(C_[2]-A_[2])  # componente y do produto vetorial (b-a)x(c-a)
        ux, uy, uz = B_[0]-A_[0], B_[1]-A_[1], B_[2]-A_[2]; vx, vy, vz = C_[0]-A_[0], C_[1]-A_[1], C_[2]-A_[2]
        nx_, ny_, nz_ = uy*vz-uz*vy, uz*vx-ux*vz, ux*vy-uy*vx; L = (nx_*nx_+ny_*ny_+nz_*nz_) ** 0.5
        if L < 1e-9 or abs(ny_) / L < 0.85: continue
        xs = (A_[0], B_[0], C_[0]); zs = (A_[2], B_[2], C_[2])
        i0 = max(0, int(np.ceil((min(xs)-X0)/P-0.5))); i1 = min(NX-1, int(np.floor((max(xs)-X0)/P-0.5)))
        j0 = max(0, int(np.ceil((min(zs)-Z0)/P-0.5))); j1 = min(NZ-1, int(np.floor((max(zs)-Z0)/P-0.5)))
        if i1 < i0 or j1 < j0: continue
        I, J = np.meshgrid(np.arange(i0, i1+1), np.arange(j0, j1+1)); x = X0+(I+0.5)*P; z = Z0+(J+0.5)*P
        d = (B_[2]-C_[2])*(A_[0]-C_[0])+(C_[0]-B_[0])*(A_[2]-C_[2])
        if abs(d) < 1e-9: continue
        l1 = ((B_[2]-C_[2])*(x-C_[0])+(C_[0]-B_[0])*(z-C_[2]))/d; l2 = ((C_[2]-A_[2])*(x-C_[0])+(A_[0]-C_[0])*(z-C_[2]))/d; l3 = 1-l1-l2
        m = (l1 > -1e-4) & (l2 > -1e-4) & (l3 > -1e-4)
        if not m.any(): continue
        cb(J[m]*NX+I[m], (l1*A_[1]+l2*B_[1]+l3*C_[1])[m])
cache = {}
def malha(p):
    if p not in cache:
        try: cache[p] = MA.ler(p)
        except Exception as e: print("falhou", p, e, file=sys.stderr); cache[p] = ([], [])
    return cache[p]
rua = np.full(NX*NZ, np.nan, dtype=np.float32)
for r in rends:
    if "/MalhaViaria/" not in r["cam"] or not r["mesh"] or not r["mesh"].endswith(".asset") or not r["ok"]: continue
    pos, tris = malha(r["mesh"])
    for s, tt in enumerate(tris):
        if s < len(r["mats"]) and r["mats"][s].startswith("Rua_Asfalto"):
            def cb(k, y):
                cur_ = rua[k]; rua[k] = np.where(np.isnan(cur_), y, np.maximum(cur_, y))
            rast(pos, tt, cb)
print("células rua", int((~np.isnan(rua)).sum()), file=sys.stderr)
np.save(os.path.dirname(__file__) + "/../rua_y.npy", rua)
res = []
for r in rends:
    if not r["mesh"] or not r["mesh"].endswith(".asset"): continue
    if not r["ok"]: continue
    pos, tris = malha(r["mesh"]); mv = "/MalhaViaria/" in r["cam"]
    for s, tt in enumerate(tris):
        mat = r["mats"][s] if s < len(r["mats"]) else "?"
        if mv and mat.startswith("Rua_Asfalto"): continue
        hit = {}
        def cb(k, y):
            ry = rua[k]; d = y - ry; m = ~np.isnan(ry) & (d > -0.02) & (d < 0.8)
            for kk, dd in zip(k[m], d[m]): hit[int(kk)] = float(dd)
        rast(pos, tt, cb)
        if len(hit) * P * P < 1.0: continue
        ks = np.array(list(hit)); ds = np.array(list(hit.values()))
        res.append((len(hit)*P*P, r["cam"], s, mat, float(ds.min()), float(ds.max()), float((X0+(ks % NX+0.5)*P).mean()), float((Z0+(ks//NX+0.5)*P).mean()), r["en"], r["act"], os.path.basename(r["mesh"])))
res.sort(reverse=True)
with open(os.path.dirname(__file__) + "/../sobras_disco.txt", "w", encoding="utf-8") as f:
    for x in res: f.write("%8.1f m² | %s [sub%d %s] d %.3f..%.3f | centro (%.1f, %.1f) | en=%s ativo=%s | %s\n" % x)
print("ok", len(res), file=sys.stderr)
