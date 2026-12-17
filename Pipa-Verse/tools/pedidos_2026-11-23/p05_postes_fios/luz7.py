# P05 (H): religar os 7 postes de luz tirados do asfalto: pé no chão exato (≤ 1 cm), fora do asfalto, ≥ 0,85 m de todo cabo ligado.
import json, pickle, numpy as np
from asset_mesh import biblioteca
src = open("plano2.py", encoding="utf-8").read()
ini = src.index("so = {}; exec("); fim = src.index("rt = json.load(")
ns = {"np": np, "json": json}; exec("import numpy as np\n" + src[ini:fim], ns); chao_y = ns["chao_y"]
cs = {}; exec(open("calcada_perto.py", encoding="utf-8").read().split("res = []")[0], cs)
def sup(x, z):
    S = cs["SET"]; return cs["superf"](x, z, S + f"Perto_{int(np.floor(x/50))}_{int(np.floor(z/50))}.unity") | cs["superf"](x, z, S + "../ReeloCity.unity")
t = pickle.load(open("setores_rede.pkl", "rb")); mp = pickle.load(open("guid_map.pkl", "rb")); L = {}; P = []
for o in t:
    if o["cena"].startswith(("Perto", "ReeloCity")) and o["raiz_fio"] and o["malha"] and o["ativo"]:
        p = mp[o["malha"][1]]
        if p not in L: L[p] = biblioteca(p)
        e = L[p].get(o["malha"][0]) or (list(L[p].values())[0] if len(L[p]) == 1 else None)
        if e: P.append(e[1] @ o["W"][:3, :3].T + o["W"][:3, 3])
P = np.vstack(P); P = P[P[:, 1] > 0.6]
from scipy.spatial import cKDTree
kd = cKDTree(P[:, [0, 2]])
def folga(x, z, ybase):
    idx = kd.query_ball_point([x, z], 1.5); Q = P[idx]; Q = Q[(Q[:, 1] > ybase + 0.5) & (Q[:, 1] < ybase + 10)]
    return float(np.linalg.norm(Q[:, [0, 2]] - [x, z], axis=1).min()) if len(Q) else 9.9
p1 = json.load(open("plano.json")); atual = {}
for m in p1["movimentos"]:
    if m["poste"] in ("Poste_rua_002", "Poste_rua_003", "Poste_rua_004", "Poste_rua_005", "Poste_rua_007", "Poste_rua_010", "Poste_056") and m["tipo"] in ("F_rua_para_calcada", "E_afastar_luz"):
        atual.setdefault(m["poste"], {"orig": m["de"], "cena": m["cena"]})["agora"] = m["para"]
res = []
for n, d in atual.items():
    x, y, z = d["agora"]; s = sup(x, z); f = folga(x, z, 0.0)
    ok = "Calcadas" in s and "Asfalto" not in s and f >= 0.85
    alvo = (x, z)
    if not ok:   # procura na calçada, ao longo da rua (até ±15 m), o ponto com folga ≥ 0,85
        best = None
        for dx in sorted(np.arange(-15, 15.01, 0.1), key=abs):
            for dz in np.arange(-2.0, 2.01, 0.05):
                q = (x + dx, z + dz)
                if folga(*q, 0.0) < 0.85: continue
                s2 = sup(*q)
                if "Calcadas" in s2 and "Asfalto" not in s2 and "Calcadas" in sup(q[0] + 0.25, q[1]) and "Calcadas" in sup(q[0], q[1] + 0.25) and "Calcadas" in sup(q[0], q[1] - 0.25):
                    best = q; break
            if best: break
        alvo = best
    yc, nc = chao_y(alvo[0], alvo[1], 2.0) if alvo else (None, None)
    r = dict(poste=n, cena=d["cena"], de=d["agora"], para=[round(alvo[0], 3), round(yc, 4), round(alvo[1], 3)] if alvo else None, chao=nc, folga=round(folga(*alvo, 0.0), 2) if alvo else None, sup=sorted(sup(*alvo)) if alvo else None)
    res.append(r); print(r)
json.dump(res, open("luz7.json", "w"), indent=1)
f = lambda v: ",".join(f"{a:.4f}" for a in v)
open("plano3_unity.txt", "w", encoding="utf-8").write("\n".join(f"MOV|H_religar_luz|{r['poste']}|{f(r['de'])}|{f([r['para'][i] - r['de'][i] for i in range(3)])}|ATIVAR" for r in res if r["para"]) + "\n")
