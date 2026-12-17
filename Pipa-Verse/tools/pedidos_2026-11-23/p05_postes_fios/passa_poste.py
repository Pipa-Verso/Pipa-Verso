# P05: cabos que passam colados a um poste SEM estar presos nele (o que a foto mostra): menor distância horizontal do cabo
# ao eixo do poste, na faixa de altura do poste, excluindo os postes onde as pontas do cabo estão presas (≤ 1,5 m).
import pickle, json, re, sys, numpy as np, collections
from scipy.spatial import cKDTree
from censo_geral import malha, perto, familia, mp
from base_glb import pontas
postes = [o for o in perto if o["raiz_poste"] == o["nome"]]
P = np.array([o["W"][:3, 3] for o in postes]); kd = cKDTree(P[:, [0, 2]])
res = []
for o in perto:
    rf = o["raiz_fio"]
    if not rf or not o["malha"]: continue
    V = malha(o["malha"])
    if V is None: continue
    W = V @ o["W"][:3, :3].T + o["W"][:3, 3]
    a, b, L = pontas(W)
    if L < 1.5: continue
    presos = set(kd.query_ball_point(a[[0, 2]], 1.5)) | set(kd.query_ball_point(b[[0, 2]], 1.5))
    sub = W[:: max(1, len(W) // 600)]
    viz = kd.query_ball_point(sub[:, [0, 2]], 0.6)
    melhor = {}
    for k, lst in enumerate(viz):
        for j in lst:
            if j in presos: continue
            y0 = P[j, 1]
            if not (y0 + 0.5 < sub[k, 1] < y0 + 9.5): continue
            d = float(np.linalg.norm(sub[k, [0, 2]] - P[j, [0, 2]]))
            if j not in melhor or d < melhor[j][0]: melhor[j] = (d, sub[k, 1] - y0)
    for j, (d, h) in melhor.items():
        res.append(dict(fam=familia(rf), cabo=rf, peca=o["nome"], cena=o["cena"], poste=postes[j]["nome"], poste_pos=P[j].round(2).tolist(), dist=round(d, 2), altura=round(float(h), 2)))
json.dump(res, open("passa_poste.json", "w"), indent=0)
print(len(res), collections.Counter((r["fam"], r["poste"].split("_")[0] + "_" + (r["poste"].split("_")[1] if "_" in r["poste"] else "")) for r in res).most_common(20))
for r in sorted(res, key=lambda r: r["dist"])[:40]: print(r)
