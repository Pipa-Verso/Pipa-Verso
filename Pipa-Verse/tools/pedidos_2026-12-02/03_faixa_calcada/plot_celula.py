# Item 03: desenha a cópia por célula (a que os SETORES do jogo desenham) da faixa branca, para conferir J059.
import sys, numpy as np
import matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
from matplotlib.collections import PolyCollection
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t09_t10_rua"); import malha_unity as MU
m = MU.ler(sys.argv[1]); P = m["pos"]; fig, ax = plt.subplots(figsize=(8, 8)); ax.set_facecolor("#333")
for s in m["subs"]:
    ind = m["idx"][s["firstByte"] // (2 if m["fmt"] == 0 else 4):][:s["indexCount"]] + s["baseVertex"]
    T = P[ind.reshape(-1, 3)]; ax.add_collection(PolyCollection(T[:, :, [0, 2]], facecolors="w", edgecolors="w", linewidths=0.1))
ax.set_xlim(*map(float, sys.argv[3:5])); ax.set_ylim(*map(float, sys.argv[5:7])); ax.set_aspect("equal"); ax.grid(True, lw=0.3, color="#777")
plt.savefig(sys.argv[2], bbox_inches="tight")
