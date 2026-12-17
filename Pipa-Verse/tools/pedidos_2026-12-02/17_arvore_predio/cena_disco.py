# O12G — lê a ReeloCity.unity DO DISCO (sem Unity, só leitura) e monta: GameObjects, Transforms com matriz de mundo,
# malhas (MeshFilter/MeshCollider) e colisores simples. Salva cena_disco.pkl para as consultas de divisa.
import re, sys, pickle, math
import numpy as np
CENA = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
cab = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?")
TIPOS = {1, 4, 33, 64, 65, 136, 135, 1001}
docs = {}; cur = None
with open(CENA, encoding="utf-8", errors="replace") as f:
    for ln in f:
        m = cab.match(ln)
        if m:
            cur = None
            t = int(m.group(1))
            if t in TIPOS:
                cur = {"t": t, "strip": bool(m.group(3)), "l": []}; docs[m.group(2)] = cur
            continue
        if cur is not None: cur["l"].append(ln)
def campo(d, nome):
    for ln in d["l"]:
        s = ln.strip()
        if s.startswith(nome + ":"): return s[len(nome) + 1:].strip()
    return None
def vec(s): return {k: float(v) for k, v in re.findall(r"(\w+): (-?[\d.eE+-]+)", s or "")}
def fid(s):
    m = re.search(r"fileID: (-?\d+)", s or ""); return m.group(1) if m else "0"
gos, trs, malhas, cols, pis = {}, {}, {}, {}, {}
for i, d in docs.items():
    t = d["t"]
    if t == 1 and not d["strip"]:
        gos[i] = {"nome": campo(d, "m_Name"), "ativo": campo(d, "m_IsActive") == "1"}
    elif t == 4:
        if d["strip"]:
            trs[i] = {"strip": True, "pi": fid(campo(d, "m_PrefabInstance")), "src": campo(d, "m_CorrespondingSourceObject")}
        else:
            trs[i] = {"strip": False, "p": vec(campo(d, "m_LocalPosition")), "r": vec(campo(d, "m_LocalRotation")), "s": vec(campo(d, "m_LocalScale")),
                      "pai": fid(campo(d, "m_Father")), "go": fid(campo(d, "m_GameObject"))}
    elif t in (33, 64):
        mm = re.search(r"fileID: (-?\d+)(?:, guid: (\w+))?", campo(d, "m_Mesh") or "")
        if mm: malhas.setdefault(fid(campo(d, "m_GameObject")), []).append((t, mm.group(1), mm.group(2)))
    elif t in (65, 136, 135):
        cols.setdefault(fid(campo(d, "m_GameObject")), []).append((t, vec(campo(d, "m_Center")), vec(campo(d, "m_Size")), campo(d, "m_Radius"), campo(d, "m_Height")))
    elif t == 1001:
        txt = "".join(d["l"])
        mods = re.findall(r"- target: \{fileID: (-?\d+), guid: (\w+), type: \d+\}\n\s+propertyPath: (.*)\n\s+value: (.*)", txt)
        src = re.search(r"m_SourcePrefab: \{fileID: -?\d+, guid: (\w+)", txt)
        pis[i] = {"pai": fid(campo(d, "m_TransformParent")), "mods": mods, "src": src.group(1) if src else None}
def mat(p, r, s):
    x, y, z, w = r.get("x", 0), r.get("y", 0), r.get("z", 0), r.get("w", 1)
    R = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
    M = np.eye(4); M[:3, :3] = R * np.array([s.get("x", 1), s.get("y", 1), s.get("z", 1)]); M[:3, 3] = [p.get("x", 0), p.get("y", 0), p.get("z", 0)]
    return M
# raiz de cada prefab instance: posição/giro/escala vindos das modificações
def pi_mat(pid):
    d = pis[pid]; p, r, s = {}, {"w": 1.0}, {"x": 1, "y": 1, "z": 1}
    for _, _, path, val in d["mods"]:
        for pre, dic in (("m_LocalPosition.", p), ("m_LocalRotation.", r), ("m_LocalScale.", s)):
            if path.startswith(pre):
                try: dic[path[len(pre):]] = float(val)
                except ValueError: pass
    return mat(p, r, s)
cache = {}
def mundo(tid, prof=0):
    if tid in cache: return cache[tid]
    t = trs.get(tid)
    if t is None or prof > 80: return np.eye(4)
    if t["strip"]:
        pid = t["pi"]; pai = pis.get(pid, {}).get("pai", "0")
        M = (mundo(pai, prof + 1) if pai != "0" else np.eye(4)) @ (pi_mat(pid) if pid in pis else np.eye(4))
    else:
        M = (mundo(t["pai"], prof + 1) if t["pai"] != "0" else np.eye(4)) @ mat(t["p"], t["r"], t["s"])
    cache[tid] = M; return M
go_tr = {t["go"]: k for k, t in trs.items() if not t["strip"]}
def caminho(gid):
    s = []; tid = go_tr.get(gid)
    while tid and tid != "0" and len(s) < 12:
        t = trs[tid]
        if t["strip"]: s.append("[PI]"); break
        s.append(gos.get(t["go"], {}).get("nome", "?")); tid = t["pai"]
    return "/".join(reversed(s))
out = {}
for gid, g in gos.items():
    tid = go_tr.get(gid)
    if tid is None: continue
    out[gid] = {"nome": g["nome"], "ativo": g["ativo"], "M": mundo(tid), "malhas": malhas.get(gid, []), "cols": cols.get(gid, []), "caminho": caminho(gid)}
piw = {pid: (mundo(d["pai"]) if d["pai"] != "0" else np.eye(4)) @ pi_mat(pid) for pid, d in pis.items()}
pickle.dump({"objs": out, "pis": pis, "piw": piw}, open(sys.argv[1], "wb"))
print("objetos", len(out), "prefab instances", len(pis))
