# Item 03 (02/12): planta 2D (só para ACHAR o lugar da foto) — desenha camadas do malha.json numa caixa.
# Uso: python plot_malha.py <malha.json> <x0> <x1> <z0> <z1> <saida.png> [rotulos]
import json, sys, numpy as np, pickle, os
import matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
from matplotlib.collections import PolyCollection
src, x0, x1, z0, z1, out = sys.argv[1], *map(float, sys.argv[2:6]), sys.argv[6]
cache = src + ".npz.pkl"
if os.path.exists(cache) and os.path.getmtime(cache) > os.path.getmtime(src): D = pickle.load(open(cache, "rb"))
else:
    d = json.load(open(src, encoding="utf-8")); D = {}
    for k, v in d.items():
        if isinstance(v, dict) and "v" in v:
            V = np.array(v["v"], float).reshape(-1, 3); T = np.array(v["t"], int).reshape(-1, 3); D[k] = V[T]
    D["_sinais"] = d.get("_sinais", []); D["_eixos"] = d.get("_eixos", [])
    pickle.dump(D, open(cache, "wb"))
cores = {"Asfalto": "#444", "Calcadas": "#d8c49a", "Canteiros_centrais": "#6a6", "Ilhas_rotatorias": "#6a6", "Quadras_novas_lotes": "#bba",
         "Sinalizacao_branca": "#fff", "Sinalizacao_amarela": "#fc0"}
fig, ax = plt.subplots(figsize=(14, 14 * (z1 - z0) / (x1 - x0)), dpi=110); ax.set_facecolor("#7a9")
ordem = [k for k in D if not k.startswith("_") and k not in ("Sinalizacao_branca", "Sinalizacao_amarela")] + ["Sinalizacao_branca", "Sinalizacao_amarela"]
for k in ordem:
    T = D[k]
    if not len(T): continue
    c = T.mean(1); m = (c[:, 0] > x0 - 20) & (c[:, 0] < x1 + 20) & (c[:, 1] > z0 - 20) & (c[:, 1] < z1 + 20)
    if not m.any(): continue
    col = cores.get(k, "#c9b" if "Calcada" in k else "#555" if "Asfalto" in k else "#999")
    ax.add_collection(PolyCollection(T[m][:, :, [0, 1]], facecolors=col, edgecolors=col, linewidths=0.2))
for s in D["_sinais"]:
    x, z = s["pos"]
    if x0 <= x <= x1 and z0 <= z <= z1: ax.plot(x, z, "r^" if s["tipo"] == "semaforo" else "bo", ms=5)
if len(sys.argv) > 7:
    for e in D["_eixos"]:
        p = np.array(e["pts"]); ax.plot(p[:, 0], p[:, 1], "c-", lw=0.5)
        i = len(p) // 2
        if x0 <= p[i, 0] <= x1 and z0 <= p[i, 1] <= z1: ax.text(p[i, 0], p[i, 1], e["nome"], fontsize=6, color="c")
ax.set_xlim(x0, x1); ax.set_ylim(z0, z1); ax.set_aspect("equal"); ax.grid(True, lw=0.3)
plt.savefig(out, bbox_inches="tight"); print(out)
