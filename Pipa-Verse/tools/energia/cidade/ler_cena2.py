# [19/10/2026] Rede elétrica — lê ReeloCity.unity + malhas .asset do disco (sem Unity):
# para cada objeto com malha em .asset: caixa no mundo (pegada XZ + altura); fios: vértices no mundo.
# Saída: cena_objs.json (pegadas) e fios_hoje.json (polilinhas dos fios/ramais)
import re, json, os, struct, math, pickle
from collections import defaultdict
ASSETS = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets"
CENA = ASSETS + "/PipaVerse/Cenas/ReeloCity.unity"
AQUI = os.path.dirname(os.path.abspath(__file__))
cab = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?")
def ler_docs(caminho, tipos):
    docs = {}; cur = None
    with open(caminho, encoding="utf-8", errors="replace") as f:
        for ln in f:
            m = cab.match(ln)
            if m:
                cur = None
                if int(m.group(1)) in tipos and not m.group(3):
                    cur = {"t": int(m.group(1)), "l": []}; docs[m.group(2)] = cur
                continue
            if cur is not None: cur["l"].append(ln)
    return docs
def campo(d, nome):
    for ln in d["l"]:
        s = ln.strip()
        if s.startswith(nome + ":"): return s[len(nome)+1:].strip()
    return None
def vec(s): return {k: float(v) for k, v in re.findall(r"(\w+): (-?[\d.eE+-]+)", s)}
def fid(s): return re.search(r"fileID: (-?\d+)", s).group(1)
docs = ler_docs(CENA, {1, 4, 33, 1001})
gos, trs, mfs, pis = {}, {}, {}, []
for i, d in docs.items():
    if d["t"] == 1: gos[i] = {"nome": campo(d, "m_Name"), "ativo": campo(d, "m_IsActive") == "1"}
    elif d["t"] == 4:
        trs[i] = {"p": vec(campo(d, "m_LocalPosition")), "r": vec(campo(d, "m_LocalRotation")), "s": vec(campo(d, "m_LocalScale")),
                  "pai": fid(campo(d, "m_Father")), "go": fid(campo(d, "m_GameObject"))}
    elif d["t"] == 33:
        m = re.search(r"fileID: (-?\d+)(?:, guid: (\w+))?", campo(d, "m_Mesh"))
        mfs[fid(campo(d, "m_GameObject"))] = (m.group(1), m.group(2))
    elif d["t"] == 1001:
        pai = campo(d, "m_TransformParent"); src = re.search(r"guid: (\w+)", campo(d, "m_SourcePrefab") or "")
        mods = {}; alvo = None; prop = None
        for ln in d["l"]:
            t_ = ln.strip()
            if t_.startswith("- target:"): alvo = re.search(r"fileID: (-?\d+)", t_).group(1)
            elif t_.startswith("propertyPath:"): prop = t_.split(":", 1)[1].strip()
            elif t_.startswith("value:") and prop:
                mods.setdefault(alvo, {})[prop] = t_.split(":", 1)[1].strip(); prop = None
        raiz = max(mods.items(), key=lambda kv: sum(k.startswith("m_LocalPosition") for k in kv[1]), default=(None, {}))[1]
        def f_(k, dv):
            try: return float(raiz.get(k, dv))
            except: return dv
        nm = next((v.get("m_Name") for v in mods.values() if "m_Name" in v), None)
        pis.append({"pai": fid(pai) if pai else "0", "guid": src.group(1) if src else None, "nome": nm,
                    "p": {"x": f_("m_LocalPosition.x", 0), "y": f_("m_LocalPosition.y", 0), "z": f_("m_LocalPosition.z", 0)},
                    "r": {"x": f_("m_LocalRotation.x", 0), "y": f_("m_LocalRotation.y", 0), "z": f_("m_LocalRotation.z", 0), "w": f_("m_LocalRotation.w", 1)},
                    "s": {"x": f_("m_LocalScale.x", 1), "y": f_("m_LocalScale.y", 1), "z": f_("m_LocalScale.z", 1)}})
del docs
def qmul(a, b):
    return {"w": a["w"]*b["w"]-a["x"]*b["x"]-a["y"]*b["y"]-a["z"]*b["z"], "x": a["w"]*b["x"]+a["x"]*b["w"]+a["y"]*b["z"]-a["z"]*b["y"],
            "y": a["w"]*b["y"]-a["x"]*b["z"]+a["y"]*b["w"]+a["z"]*b["x"], "z": a["w"]*b["z"]+a["x"]*b["y"]-a["y"]*b["x"]+a["z"]*b["w"]}
def qrot(q, v):
    u = (q["x"], q["y"], q["z"]); w = q["w"]
    t = [2*c for c in (u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0])]
    c2 = (u[1]*t[2]-u[2]*t[1], u[2]*t[0]-u[0]*t[2], u[0]*t[1]-u[1]*t[0])
    return tuple(v[k] + w*t[k] + c2[k] for k in range(3))
ID = ((0,0,0), {"x":0,"y":0,"z":0,"w":1}, (1,1,1), [], True)
memo = {}
def mundo(ti):
    if ti == "0" or ti not in trs: return ID
    if ti in memo: return memo[ti]
    t = trs[ti]; pp, pr, ps, cam, at = mundo(t["pai"])
    rp = qrot(pr, (t["p"]["x"]*ps[0], t["p"]["y"]*ps[1], t["p"]["z"]*ps[2]))
    g = gos.get(t["go"], {"nome": "?", "ativo": True})
    r = ((pp[0]+rp[0], pp[1]+rp[1], pp[2]+rp[2]), qmul(pr, t["r"]), (ps[0]*t["s"]["x"], ps[1]*t["s"]["y"], ps[2]*t["s"]["z"]), cam + [g["nome"]], at and g["ativo"])
    memo[ti] = r; return r
import sys; sys.setrecursionlimit(10000)
# guid -> arquivo .asset
guids = {g for (_, g) in mfs.values() if g} | {p['guid'] for p in pis if p['guid']}
g2f = {}
for raiz, _, arqs in os.walk(ASSETS):
    for a in arqs:
        if a.endswith((".asset.meta", ".glb.meta", ".prefab.meta", ".fbx.meta", ".FBX.meta", ".obj.meta")):
            with open(os.path.join(raiz, a), encoding="utf-8", errors="replace") as f:
                for ln in f:
                    if ln.startswith("guid:"):
                        g = ln.split()[1]
                        if g in guids: g2f[g] = os.path.join(raiz, a[:-5])
                        break
FIO = re.compile(r"^(Fios|Fios_LN|Ramal|ANTIGA_Ramal)", re.I)
por_arq = defaultdict(set)
for go, (f, g) in mfs.items():
    if g in g2f: por_arq[g2f[g]].add(f)
aabb, verts = {}, {}
nomes_malha = {}
for arq, ids in por_arq.items():
    if arq.endswith('.glb'): continue
    md = ler_docs(arq, {43})
    for i, d in md.items():
        if i not in ids: continue
        nm = campo(d, "m_Name") or ""; nomes_malha[i] = nm
        txt = "".join(d["l"]); k = txt.rfind("m_LocalAABB:")
        c = vec(re.search(r"m_Center: (\{[^}]*\})", txt[k:]).group(1)); e = vec(re.search(r"m_Extent: (\{[^}]*\})", txt[k:]).group(1))
        aabb[i] = ((c["x"], c["y"], c["z"]), (e["x"], e["y"], e["z"]))
        if FIO.match(nm):
            n = int(campo(d, "m_VertexCount")); hexs = campo(d, "_typelessdata"); ds = int(campo(d, "m_DataSize"))
            b = bytes.fromhex(hexs); st = ds // n if n else 0
            verts[i] = [struct.unpack_from("<3f", b, j*st) for j in range(n)] if st >= 12 else []
import numpy as np
def glb_caixa(arq):
    with open(arq, "rb") as f: b = f.read()
    n = struct.unpack_from("<I", b, 12)[0]; J = json.loads(b[20:20+n])
    def mat(nd):
        if "matrix" in nd: return np.array(nd["matrix"]).reshape(4, 4).T
        T = np.eye(4); T[:3, 3] = nd.get("translation", [0, 0, 0])
        x, y, z, w = nd.get("rotation", [0, 0, 0, 1])
        R = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
        S = np.diag(nd.get("scale", [1, 1, 1])); M = np.eye(4); M[:3, :3] = R @ S; return T @ M
    lo, hi = np.full(3, 1e9), np.full(3, -1e9)
    def visita(i, P):
        nd = J["nodes"][i]; M = P @ mat(nd)
        if "mesh" in nd:
            for pr in J["meshes"][nd["mesh"]]["primitives"]:
                a = J["accessors"][pr["attributes"]["POSITION"]]
                for c in np.array(np.meshgrid(*zip(a["min"], a["max"]))).T.reshape(-1, 3):
                    w = (M @ np.append(c, 1))[:3]; lo[:] = np.minimum(lo, w); hi[:] = np.maximum(hi, w)
        for k in nd.get("children", []): visita(k, M)
    for sc in J.get("scenes", [{"nodes": list(range(len(J["nodes"])))}]):
        for i in sc["nodes"]: visita(i, np.eye(4))
    c = (lo + hi) / 2; e = (hi - lo) / 2
    return ((-c[0], c[1], c[2]), (e[0], e[1], e[2]))
glbc = {}
for g in [g for (_, g) in mfs.values()] + [p["guid"] for p in pis]:
    if g in g2f and g2f[g].endswith(".glb") and g not in glbc:
        try: glbc[g] = glb_caixa(g2f[g])
        except Exception as ex: print("glb", g2f[g], ex)
objs, fios = [], []
for ti, t in trs.items():
    go = t["go"]; m = mfs.get(go)
    if not m: continue
    cx = aabb.get(m[0]) or (glbc.get(m[1]) if m[1] in g2f and g2f[m[1]].endswith('.glb') else None)
    if cx is None: continue
    p, r, s, cam, at = mundo(ti)
    if not at: continue
    c, e = cx
    cantos = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            for sz in (-1, 1):
                v = (c[0]+sx*e[0], c[1]+sy*e[1], c[2]+sz*e[2])
                w = qrot(r, (v[0]*s[0], v[1]*s[1], v[2]*s[2])); cantos.append((p[0]+w[0], p[1]+w[1], p[2]+w[2]))
    ys = [k[1] for k in cantos]
    pe = [cantos[k] for k in (0, 2, 6, 4)]  # base: (-,-,-),( -,+,-)… usar só x,z dos 4 de y- no local
    pe = [(round(q[0], 2), round(q[2], 2)) for q in (cantos[0], cantos[4], cantos[5], cantos[1])]
    nome = gos[go]["nome"]
    objs.append({"glb": bool(m[1] in g2f and g2f[m[1]].endswith(".glb")), "n": nome, "c": "/".join(cam[1:-1][:3]), "pe": pe, "y0": round(min(ys), 2), "y1": round(max(ys), 2)})
    if m[0] in verts and FIO.match(nome):
        vs = [qrot(r, (v[0]*s[0], v[1]*s[1], v[2]*s[2])) for v in verts[m[0]]]
        fios.append({"n": nome, "c": "/".join(cam[1:-1][:3]), "v": [(round(p[0]+v[0], 2), round(p[2]+v[2], 2), round(p[1]+v[1], 2)) for v in vs]})
pref = []
for pi in pis:
    pp, pr, ps, cam, at = mundo(pi["pai"])
    if not at or pi["pai"] not in trs: continue
    rp = qrot(pr, (pi["p"]["x"]*ps[0], pi["p"]["y"]*ps[1], pi["p"]["z"]*ps[2]))
    pref.append({"n": pi["nome"] or os.path.basename(g2f.get(pi["guid"], "?")), "c": "/".join(cam[1:][:3]), "x": round(pp[0]+rp[0], 2), "y": round(pp[2]+rp[2], 2), "z": round(pp[1]+rp[1], 2)})
json.dump(pref, open(os.path.join(AQUI, "cena_prefabs.json"), "w", encoding="utf-8"), ensure_ascii=False)
print(len(pref), "instâncias de prefab com posição")
for pi in pis:
    if pi["guid"] not in glbc: continue
    pp, pr, ps, cam, at = mundo(pi["pai"])
    if not at: continue
    t = pi; rp = qrot(pr, (t["p"]["x"]*ps[0], t["p"]["y"]*ps[1], t["p"]["z"]*ps[2])); p = (pp[0]+rp[0], pp[1]+rp[1], pp[2]+rp[2])
    r = qmul(pr, t["r"]); s_ = (ps[0]*t["s"]["x"], ps[1]*t["s"]["y"], ps[2]*t["s"]["z"]); c, e = glbc[pi["guid"]]
    cantos = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            for sz in (-1, 1):
                v = (c[0]+sx*e[0], c[1]+sy*e[1], c[2]+sz*e[2]); w = qrot(r, (v[0]*s_[0], v[1]*s_[1], v[2]*s_[2])); cantos.append((p[0]+w[0], p[1]+w[1], p[2]+w[2]))
    ys = [k[1] for k in cantos]
    objs.append({"glb": True, "pi": True, "n": pi["nome"] or os.path.basename(g2f[pi["guid"]]), "c": "/".join(cam[1:][:3]),
                 "pe": [(round(q[0], 2), round(q[2], 2)) for q in (cantos[0], cantos[4], cantos[5], cantos[1])], "y0": round(min(ys), 2), "y1": round(max(ys), 2)})
json.dump(objs, open(os.path.join(AQUI, "cena_objs.json"), "w", encoding="utf-8"), ensure_ascii=False)
json.dump(fios, open(os.path.join(AQUI, "fios_hoje.json"), "w", encoding="utf-8"), ensure_ascii=False)
print(len(objs), "objetos com malha .asset;", len(fios), "fios/ramais;", len(g2f), "arquivos de malha")
