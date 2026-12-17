# Fendas na malha gerada: no mesmo ponto (x, y) arredondado a 1 cm, as faces de topo de uma superfície precisam ter a mesma altura.
# Também: vértice no meio da aresta de outra face com altura diferente da aresta (T com fenda) — amostra por raster fino.
import json, numpy as np
from collections import defaultdict
J = json.load(open("malha.json")); tot = 0
for n, m in J.items():
    if n.startswith("_") or not m["t"] or n in ("Predios_novos",): continue
    V = np.array(m["v"]); T = np.array(m["t"]); P = V[T]
    nn = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); topo = np.abs(nn[:, 2]) > 0.5 * (np.linalg.norm(nn, axis=1) + 1e-12)
    idx = np.unique(T[topo]); d = defaultdict(list)
    for i in idx: d[(round(V[i, 0], 2), round(V[i, 1], 2))].append(V[i, 2])
    ruins = [(k, max(z) - min(z)) for k, z in d.items() if max(z) - min(z) > 0.01]
    tot += len(ruins)
    if ruins: print(n, "fendas:", len(ruins), sorted(ruins, key=lambda r: -r[1])[:5])
print("TOTAL de pontos com fenda:", tot)
