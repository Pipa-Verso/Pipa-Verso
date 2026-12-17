# P05: o que está embaixo de cada poste de luz perto da faixa (malhas das cenas de setor) e a faixa mais perto
import re, json, glob, pickle, numpy as np
from asset_mesh import biblioteca_tri
mp = pickle.load(open("guid_map.pkl", "rb"))
SET = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Gerado/Cidade/Setores/"
cab = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?\n", re.M)
def q2m(x, y, z, w): return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
def v3(s): return [float(a) for a in re.findall(r"[xyzw]: (-?[\d.eE+-]+)", s)]
def objs(f):
    parts = cab.split(open(f, encoding="utf-8", errors="replace").read()); gos, trs, mfs = {}, {}, {}
    for k in range(1, len(parts), 4):
        tp, i, st, b = parts[k], parts[k+1], parts[k+2], parts[k+3]
        if tp == "1": m = re.search(r"m_Name: (.*)", b); gos[i] = m.group(1).strip() if m else ""
        elif tp == "4" and not st:
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b).group(1); M = np.eye(4)
            M[:3, :3] = q2m(*v3(re.search(r"m_LocalRotation: \{.*\}", b).group(0))) * np.array(v3(re.search(r"m_LocalScale: \{.*\}", b).group(0)))
            M[:3, 3] = v3(re.search(r"m_LocalPosition: \{.*\}", b).group(0)); trs[i] = (g, re.search(r"m_Father: \{fileID: (-?\d+)\}", b).group(1), M)
        elif tp in ("33", "64") and not st:
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b).group(1); m = re.search(r"m_Mesh: \{fileID: (-?\d+)(?:, guid: (\w+))?", b)
            if m and m.group(2): mfs.setdefault(g, []).append((tp, m.group(1), m.group(2)))
    g2t = {v[0]: k for k, v in trs.items()}; cache = {}
    def W(ti):
        if ti in cache: return cache[ti]
        g, fa, M = trs[ti]; r = M if fa not in trs else W(fa) @ M; cache[ti] = r; return r
    for g, l in mfs.items():
        if g in g2t:
            for tp, fid, guid in l: yield gos.get(g, ""), tp, W(g2t[g]), fid, guid
def caminho_guid(g):
    if g in mp: return mp[g]
    ms = glob.glob(f"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Gerado/*/{g}*.asset")
    return None
LIBS = {}; OBJS = {}
E = json.load(open("luz_perto_faixa.json")); res = []
rt = json.load(open("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json"))
for m in E:
    x, z = m["de"][0], m["de"][2]; cx, cz = int(np.floor(x / 50)), int(np.floor(z / 50)); embaixo = []
    for f in [SET + f"Perto_{cx}_{cz}.unity"] + [SET + "../ReeloCity.unity"]:
        if f not in OBJS:
            try: OBJS[f] = list(objs(f))
            except FileNotFoundError: OBJS[f] = []
        it = OBJS[f]
        for nome, tp, Wm, fid, guid in it:
            if nome.startswith(("Poste", "Fios", "Ramal")): continue
            p = mp.get(guid)
            if p is None: continue
            if p in LIBS: lib = LIBS[p]
            else:
                try: lib = LIBS[p] = biblioteca_tri(p)
                except Exception: LIBS[p] = {}; continue
            ent = lib.get(fid) or (list(lib.values())[0] if len(lib) == 1 else None)
            if not ent: continue
            _, P, T = ent; Pw = P @ Wm[:3, :3].T + Wm[:3, 3]
            if not (Pw[:, 0].min() - 0.5 < x < Pw[:, 0].max() + 0.5 and Pw[:, 2].min() - 0.5 < z < Pw[:, 2].max() + 0.5): continue
            A, B, C = Pw[T[:, 0]], Pw[T[:, 1]], Pw[T[:, 2]]
            def s(P1, P2): return (P2[:, 0] - P1[:, 0]) * (z - P1[:, 2]) - (P2[:, 2] - P1[:, 2]) * (x - P1[:, 0])
            d1, d2, d3 = s(A, B), s(B, C), s(C, A); dentro = ((d1 >= 0) & (d2 >= 0) & (d3 >= 0)) | ((d1 <= 0) & (d2 <= 0) & (d3 <= 0))
            if dentro.any():
                ys = ((A + B + C) / 3)[dentro][:, 1]; embaixo.append((nome, "col" if tp == "64" else "vis", round(float(ys.max()), 2)))
    # faixa mais perto
    best = (99, None)
    for fx in rt["faixas"]:
        pts = np.array(fx["pts"])
        for i in range(len(pts) - 1):
            a, b = pts[i], pts[i + 1]; d = b - a; t = np.clip(np.dot([x, z] - a, d) / max(np.dot(d, d), 1e-9), 0, 1); dd = np.linalg.norm(a + d * t - [x, z])
            if dd < best[0]: best = (dd, fx["classe"], fx["id"])
    res.append(dict(poste=m["poste"], pos=m["de"], faixa=round(best[0], 2), classe=best[1], faixa_id=best[2], embaixo=sorted(set(embaixo))))
    print(m["poste"], m["de"], "faixa", round(best[0], 2), best[1], "| embaixo:", sorted(set(embaixo)))
json.dump(res, open("luz_perto_faixa_sob.json", "w"), indent=1)
