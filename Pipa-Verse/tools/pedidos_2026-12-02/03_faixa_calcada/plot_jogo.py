# Item 03 (02/12) — planta 2D das malhas DO JOGO (cena do disco, cena_na_caixa.json) numa caixa — só para ACHAR/mostrar.
# Uso: python plot_jogo.py x0 x1 z0 z1 saida.png [filtro_nome ...]
import sys, os, json, numpy as np
import matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
from matplotlib.collections import PolyCollection
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t09_t10_rua"); import malha_unity as MU
AQUI = os.path.dirname(os.path.abspath(__file__)); A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
x0, x1, z0, z1 = map(float, sys.argv[1:5]); out = sys.argv[5]; filtros = sys.argv[6:]
objs = json.load(open(os.path.join(AQUI, "cena_na_caixa.json"), encoding="utf-8"))
def qrot(q, v):
    x, y, z, w = q; u = np.array([x, y, z]); return 2*(v @ u)[:, None]*u + (w*w - u @ u)*v + 2*w*np.cross(u, v)
cor = lambda n: ("#fff" if "branca" in n else "#fc0" if "amarela" in n else "#333" if "Asfalto" in n and "base" not in n else
                 "#e55" if "quadra" in n else "#c9a" if "frestas" in n else "#d8c49a" if "Calcada" in n else "#6a6" if "Canteiro" in n or "Ilhas" in n else None)
ordem = lambda o: (0 if "Asfalto" in o["caminho"] else 1 if "frestas" in o["caminho"] else 2 if "Calcada" in o["caminho"] else 4 if "Sinaliz" in o["caminho"] else 3)
fig, ax = plt.subplots(figsize=(12, 12 * (z1 - z0) / (x1 - x0)), dpi=110); ax.set_facecolor("#7a9")
leg = []
for o in sorted(objs, key=ordem):
    n = o["caminho"]; c = cor(n)
    if c is None or (filtros and not any(f in n for f in filtros)): continue
    m = MU.ler(os.path.join(A, o["malha"])); P = qrot(o["rot"], m["pos"] * np.array(o["esc"])) + np.array(o["pos"])
    ib = m["idx"]
    for s in m["subs"]:
        ind = ib[s["firstByte"] // (2 if m["fmt"] == 0 else 4):][:s["indexCount"]] + s["baseVertex"]
        T = P[ind.reshape(-1, 3)]; cc = T.mean(1)
        k = (cc[:, 0] > x0 - 5) & (cc[:, 0] < x1 + 5) & (cc[:, 2] > z0 - 5) & (cc[:, 2] < z1 + 5)
        # só o topo (normal para cima): a face da guia some
        nz = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])[:, 1]; k &= np.abs(nz) > 1e-6
        if k.any():
            ax.add_collection(PolyCollection(T[k][:, :, [0, 2]], facecolors=c, edgecolors=c, linewidths=0.15, alpha=0.75 if "quadra" in n else 1))
            leg.append(n.split("/")[-1])
ax.set_xlim(x0, x1); ax.set_ylim(z0, z1); ax.set_aspect("equal"); ax.grid(True, lw=0.3)
ax.set_title(" | ".join(sorted(set(leg)))[:200], fontsize=7); plt.savefig(out, bbox_inches="tight"); print(out)
