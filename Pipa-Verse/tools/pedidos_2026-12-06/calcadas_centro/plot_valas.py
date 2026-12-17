# 06/12 — planta ampliada das valas (sobras de asfalto velho à mostra dentro da calçada) em vermelho. Uso: python plot_valas.py pref x0 x1 z0 z1 saida
import sys, os, json, pickle, numpy as np
import matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
from matplotlib.patches import Polygon as MP
from shapely.geometry import shape
AQUI = os.path.dirname(os.path.abspath(__file__)); pref, x0, x1, z0, z1, out = sys.argv[1], *map(float, sys.argv[2:6]), sys.argv[6]
G = pickle.load(open(os.path.join(AQUI, f"_cache_{pref}.pkl"), "rb"))
fig, ax = plt.subplots(figsize=(9, 9 * (z1 - z0) / (x1 - x0)), dpi=110); ax.set_facecolor("#7a9")
def des(g, cor, z, ec="none"):
    for p in (g.geoms if hasattr(g, "geoms") else [g]):
        if p.is_empty: continue
        ax.add_patch(MP(np.array(p.exterior.coords), closed=True, fc=cor, ec=ec, lw=0.3, zorder=z))
        for h in p.interiors: ax.add_patch(MP(np.array(h.coords), closed=True, fc="#7a9", ec=ec, lw=0.3, zorder=z + 0.1))
des(G["LOTE"], "#bba", 1); des(G["ASF"], "#3a3a3a", 2); des(G["CAL"], "#d8c49a", 3); des(G["CANT"], "#5a5", 3); des(G["PRED"], "#8a6a8a", 4)
vj = os.path.join(AQUI, f"valas_{pref}.json")
if os.path.exists(vj):
    for v in json.load(open(vj, encoding="utf-8")): des(shape(v["poligono"]), "#e22", 5, "k")
ax.set_xlim(x0, x1); ax.set_ylim(z0, z1); ax.set_aspect("equal"); ax.grid(True, lw=0.3); ax.set_title(f"{pref}: vermelho = asfalto velho à mostra dentro da calçada", fontsize=8)
plt.savefig(out, bbox_inches="tight"); plt.close(fig); print(out)
