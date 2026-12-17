# P05: os 7 destinos do passo H não podem cair em cima de outro objeto (banco, lixeira, árvore, porta, prédio): colisores/malhas a 0,4 m
import json, numpy as np
ns = {}; exec(open("sob_poste.py", encoding="utf-8").read().split("LIBS = {}; OBJS = {}")[0], ns)
from asset_mesh import biblioteca_tri
L, O = {}, {}
def perto(x, z, y0, r=0.4):
    out = set()
    for f in [ns["SET"] + f"Perto_{int(np.floor(x/50))}_{int(np.floor(z/50))}.unity", ns["SET"] + "../ReeloCity.unity"]:
        if f not in O: O[f] = list(ns["objs"](f))
        for nome, tp, Wm, fid, guid in O[f]:
            if nome.startswith(("Fios", "Ramal")) or nome.split("_c_")[0] in ("Calcadas", "Asfalto_ruas", "Chao_grama_cidade", "Asfalto_base", "Asfalto"): continue
            p = ns["mp"].get(guid)
            if p is None: continue
            if p not in L:
                try: L[p] = biblioteca_tri(p)
                except Exception: L[p] = {}
            e = L[p].get(fid) or (list(L[p].values())[0] if len(L[p]) == 1 else None)
            if not e: continue
            P = e[1] @ Wm[:3, :3].T + Wm[:3, 3]
            if not (P[:, 0].min() - r < x < P[:, 0].max() + r and P[:, 2].min() - r < z < P[:, 2].max() + r): continue
            m = (np.abs(P[:, 0] - x) < r + 1.5) & (np.abs(P[:, 2] - z) < r + 1.5) & (P[:, 1] > y0 + 0.2) & (P[:, 1] < y0 + 8)
            if not m.any(): continue
            d = np.linalg.norm(P[m][:, [0, 2]] - [x, z], axis=1).min()
            if d < r: out.add((nome[:45], tp, round(float(d), 2)))
    return sorted(out, key=lambda x: x[2])
cx = json.load(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/caixas.json"))
def predio(x, z):
    best = (99, None)
    for b in cx:
        C = np.array(b["c"]); A = np.array([b["ax"], b["ay"], b["az"]]); Lg = np.linalg.norm(A, axis=1)
        if (Lg == 0).any() or np.linalg.norm(C[[0, 2]] - [x, z]) > 40: continue
        U = A / Lg[:, None]; q = U @ (np.array([x, C[1], z]) - C); fora = np.maximum(np.abs(q) - Lg, 0); d = float(np.linalg.norm(fora[[0, 2]]))
        if d < best[0]: best = (d, b["dono"])
    return best
for r in json.load(open("luz7.json")):
    x, y, z = r["para"]
    print(r["poste"], r["para"], "| objetos a < 0,4 m:", perto(x, z, y), "| prédio/casa mais perto:", tuple(round(v, 2) if isinstance(v, float) else v for v in predio(x, z)))
