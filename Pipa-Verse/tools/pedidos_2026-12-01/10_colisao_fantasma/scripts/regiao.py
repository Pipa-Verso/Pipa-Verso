# Lista colisores ativos cuja caixa no mundo encosta na região (rotatória) e mede o que há DENTRO do anel de asfalto.
import sys, os, re, base; base.carregar(sys.argv[1]); from base import *
import malha
CX, CZ, RI, RE = float(sys.argv[2]), float(sys.argv[3]), float(sys.argv[4]), float(sys.argv[5])
A = os.environ.get("PV_ASSETS", r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/")
def aabb(path, fid):
    f = A + path
    if not os.path.exists(f) or not path.endswith(".asset"): return None
    with open(f, encoding="utf-8", errors="replace") as h: head = h.read(4000)
    c = re.search(r"m_LocalAABB:\s*\n\s*m_Center: \{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+)\}\s*\n\s*m_Extent: \{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+)\}", head)
    if not c:
        with open(f, encoding="utf-8", errors="replace") as h: txt = h.read()
        c = re.search(r"m_LocalAABB:\s*\n\s*m_Center: \{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+)\}\s*\n\s*m_Extent: \{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+)\}", txt)
    if not c: return None
    v = [float(x) for x in c.groups()]; return np.array(v[:3]), np.array(v[3:])
def M3(r, s):
    x,y,z,w = r; R = np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
    return R * np.array(s)
cache_m = {}
res = []
for c in COL:
    gid = c["go"]; tid = GO2TR.get(gid)
    if not tid or c["en"] == "0" or c["trig"] == "1" or not ativo_hier(tid): continue
    P, R, S = mundo(tid); P = np.array(P); M = M3(R, S)
    if c["cls"] == "65":
        ce = np.array(c.get("center") or (0,0,0)); sz = np.array(c.get("size") or (1,1,1))
        cw = P + M @ ce; ext = np.abs(M) @ (sz/2)
        if abs(cw[0]-CX) < RE+ext[0] and abs(cw[2]-CZ) < RE+ext[2]:
            d = np.hypot(cw[0]-CX, cw[2]-CZ)
            res.append(("BOX", caminho(tid), "centro (%.1f,%.2f,%.1f) meia (%.2f,%.2f,%.2f) dist %.1f" % (cw[0],cw[1],cw[2],ext[0],ext[1],ext[2],d), MF.get(gid) is not None and MR.get(gid)=="1"))
        continue
    if c["cls"] != "64" or not c.get("mesh") or not c["mesh"][1]: 
        if c["cls"] in ("135","136"):
            if np.hypot(P[0]-CX, P[2]-CZ) < RE+3: res.append(("CAPS/ESF", caminho(tid), str(P), True))
        continue
    path = G.get(c["mesh"][1]);
    if not path: continue
    if not path.endswith(".asset"):
        if np.hypot(P[0]-CX, P[2]-CZ) < RE+20: res.append(("MESH(glb: %s)" % path, caminho(tid), str(P), MR.get(gid)=="1"))
        continue
    if (path, c["mesh"][0]) not in cache_m:
        try: cache_m[(path, c["mesh"][0])] = malha.ler(A + path, c["mesh"][0])
        except Exception as e: cache_m[path] = None
    m = cache_m[(path, c["mesh"][0])]
    if m is None: continue
    W = m["pos"] @ M.T + P
    tri = m["tri"]
    C = W[tri].mean(1); d = np.hypot(C[:,0]-CX, C[:,2]-CZ)
    sel = (d > RI) & (d < RE) & (W[tri].max(1)[:,1] > 0.05) & (W[tri].min(1)[:,1] < 2.5)
    if sel.sum() == 0: continue
    ys = W[tri[sel]][:,:,1]
    res.append(("MESH", caminho(tid), "%s | tri no anel %d | y %.3f..%.3f | visual=%s" % (path, sel.sum(), ys.min(), ys.max(), nome_malha(MF.get(gid))), MR.get(gid)=="1"))
for r in res: print(r)
