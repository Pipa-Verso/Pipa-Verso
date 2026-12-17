# [19/10/2026] Enfeites nos fios (tênis + rabiolas): reconstrói o eixo de cada cabo dos vãos da Vila e da Laje Nova
# a partir dos vértices lidos da cena do Unity (../cidade/fios_hoje.json) -> cabos.json
import json, numpy as np
F = json.load(open("../cidade/fios_hoje.json", encoding="utf-8"))
out = []
for f in F:
    if f["n"].startswith("Ramal"): continue
    V = np.array(f["v"], float)                       # x, y(=z Unity), z(altura)
    xy = V[:, :2]; i0 = np.argmax(np.linalg.norm(xy - xy.mean(0), axis=1)); a = xy[i0]
    b = xy[np.argmax(np.linalg.norm(xy - a, axis=1))]; L = np.linalg.norm(b - a); u = (b - a) / L; n = np.array([-u[1], u[0]])
    t = (xy - a) @ u / L; lat = (xy - a) @ n
    bins = np.linspace(0.0, 1.0, 13); por_bin = []
    for tb in bins:
        m = np.abs(t - tb) < 0.035
        P = np.c_[V[m], lat[m]]
        cent = []
        usado = np.zeros(len(P), bool)
        for i in range(len(P)):
            if usado[i]: continue
            d = np.linalg.norm(P[:, [3, 2]] - P[i, [3, 2]], axis=1); g = (d < 0.12) & ~usado; usado |= g
            cent.append(P[g].mean(0))
        cent.sort(key=lambda c: (-round(c[2], 1), c[3])); por_bin.append(cent)
    k = int(np.bincount([len(c) for c in por_bin]).argmax())
    cabos = [[] for _ in range(k)]
    for cent in por_bin:
        if len(cent) != k: continue
        for j in range(k): cabos[j].append([round(float(x), 3) for x in cent[j][:3]])
    out.append({"nome": f["n"], "bairro": "LN" if "LN" in f["n"] else "Vila", "a": a.tolist(), "b": b.tolist(), "L": round(float(L), 2), "cabos": cabos})
json.dump(out, open("cabos.json", "w"), indent=0)
import collections
print(len(out), "vãos;", collections.Counter((o["bairro"], len(o["cabos"])) for o in out))
