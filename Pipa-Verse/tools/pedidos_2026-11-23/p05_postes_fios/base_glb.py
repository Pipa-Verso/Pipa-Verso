# P05: censo no .glb ORIGINAL (19/10): pontas de cada fio/ramal x porcelana (isolador) do poste mais perto. Espaço glTF.
import numpy as np, json, sys
from glb import *
from scipy.spatial import cKDTree
R = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/RedeEletrica/"
gp = Glb(R + "RE_Postes.glb")
porc = {mi: np.vstack([P for m, P in gp.prims(mi) if m == "EN_Porcelana"]) for mi in range(len(gp.J["meshes"]))}
def tr(n):
    M = quat_mat(n.get("rotation", [0, 0, 0, 1])); t = np.array(n.get("translation", [0, 0, 0])); return M, t
postes = []
for n in gp.J["nodes"]:
    M, t = tr(n); postes.append((n["name"], n["mesh"], M, t))
def pontas(P):
    "centros das duas pontas de um tubo/catenária: extremos ao longo do eixo horizontal principal"
    c = P[:, [0, 2]]; d = c - c.mean(0); u = np.linalg.svd(d, full_matrices=False)[2][0]; s = d @ u
    L = s.max() - s.min(); k = max(0.02, 0.01 * L)
    return P[s <= s.min() + k].mean(0), P[s >= s.max() - k].mean(0), L
if __name__ == "__main__":
    pts = np.vstack([porc[mi] @ M.T + t for _, mi, M, t in postes])
    dono = np.concatenate([[i] * len(porc[mi]) for i, (_, mi, M, t) in enumerate(postes)])
    kd = cKDTree(pts); pos = np.array([t for *_, t in postes]); kdp = cKDTree(pos[:, [0, 2]])
    res = {}
    for f in ["RE_Fiacao.glb", "RE_Ramais.glb"]:
        g = Glb(R + f)
        for n in g.J["nodes"]:
            if "mesh" not in n: continue
            M, t = tr(n)
            for k, (mat, P) in enumerate(g.prims(n["mesh"])):
                if mat.startswith("EN_"): continue
                W = P @ M.T + t; a, b, L = pontas(W)
                ds = []
                for e in (a, b):
                    d, i = kd.query(e); ds.append((float(d), postes[dono[i]][0]))
                res[f"{n['name']}#{k}"] = {"arq": f, "mat": mat, "a": a.tolist(), "b": b.tolist(), "L": float(L), "d": ds}
    json.dump(res, open("base_glb.json", "w"))
    import collections
    for f in ["RE_Fiacao.glb", "RE_Ramais.glb"]:
        v = [r for r in res.values() if r["arq"] == f]
        dd = np.array([x["d"][0][0] for x in v] + [x["d"][1][0] for x in v])
        print(f, len(v), "fios; pontas:", len(dd), "dist p50/p95/max", np.percentile(dd, 50).round(3), np.percentile(dd, 95).round(3), dd.max().round(3), ">5cm:", (dd > 0.05).sum(), ">0.5m:", (dd > 0.5).sum())
