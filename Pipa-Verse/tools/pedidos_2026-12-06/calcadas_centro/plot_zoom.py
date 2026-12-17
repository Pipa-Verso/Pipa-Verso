# 06/12 — planta de cima ampliada (SÓ LEITURA) com as paredes (guia) que voltaram, em azul-claro; asfalto por objeto.
# Uso: python plot_zoom.py prefixo_cache x0 x1 z0 z1 saida.png
import sys, os, pickle, numpy as np
import matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
from matplotlib.patches import Polygon as MP
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t06b_chao_azul"); import aplicar as T
AQUI = os.path.dirname(os.path.abspath(__file__))
pref, x0, x1, z0, z1, out = sys.argv[1], *map(float, sys.argv[2:6]), sys.argv[6]
G = pickle.load(open(os.path.join(AQUI, f"_cache_{pref}.pkl"), "rb"))
fig, ax = plt.subplots(figsize=(9, 9 * (z1 - z0) / (x1 - x0)), dpi=120); ax.set_facecolor("#7a9")
def des(g, cor, z, a=1):
    for p in (g.geoms if hasattr(g, "geoms") else [g]):
        if p.is_empty: continue
        ax.add_patch(MP(np.array(p.exterior.coords), closed=True, fc=cor, ec="k", lw=0.2, zorder=z, alpha=a))
        for h in p.interiors: ax.add_patch(MP(np.array(h.coords), closed=True, fc="#7a9", ec="k", lw=0.2, zorder=z + 0.1))
des(G["LOTE"], "#bba", 1); des(G["ASF"], "#3a3a3a", 2); des(G["CAL"], "#d8c49a", 3, 0.85); des(G["CANT"], "#5a5", 3)
F = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-12-02\04_mancha_azul\antes\centro_apagar"; O = np.array([371.0, 0, 371.5])
if "depois" in pref:
    for n in (4, 7, 8, 9, 12, 15, 16, 17, 18, 20, 21, 22, 23, 25):
        m = T.ler(os.path.join(F, f"Bairro_Centro_Calcada_quadra_{n}.asset")); P = m["pos"] + O
        for t in T.tris(m, 0):
            tri = P[t]; nz = np.cross(tri[1] - tri[0], tri[2] - tri[0])
            if abs(nz[1]) < 0.3 * np.linalg.norm(nz): ax.plot(tri[:, 0], tri[:, 2], "-", color="#0cf", lw=1.2, zorder=6)
ax.set_xlim(x0, x1); ax.set_ylim(z0, z1); ax.set_aspect("equal"); ax.grid(True, lw=0.3)
ax.set_title(f"{pref}  x {x0:.0f}-{x1:.0f} z {z0:.0f}-{z1:.0f}  (azul-claro = guia que volta)", fontsize=8)
plt.savefig(out, bbox_inches="tight"); plt.close(fig); print(out)
