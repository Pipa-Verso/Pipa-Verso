import json, re, os, matplotlib
matplotlib.use("Agg"); import matplotlib.pyplot as plt
from matplotlib.collections import PolyCollection, LineCollection
AQUI = os.path.dirname(os.path.abspath(__file__)); M = r"D:/Pipa Verse/Pipa-Verse/tools/malha/malha.json"
J = json.load(open(M, encoding="utf-8"))
fig, ax = plt.subplots(figsize=(30, 22), dpi=60); ax.set_facecolor("#dfe8d6")
for k, cor in (("Calcadas", "#c9c6bf"), ("Asfalto", "#55575c"), ("Canteiros_centrais", "#9bb98a"), ("Ilhas_rotatorias", "#9bb98a")):
    v, t = J[k]["v"], J[k]["t"]
    ax.add_collection(PolyCollection([[(v[a][0], v[a][1]) for a in tri] for tri in t], facecolor=cor, edgecolor="none"))
O = json.load(open(os.path.join(AQUI, "cena_objs.json"), encoding="utf-8"))
pol = [o["pe"] for o in O if o["c"] and not o["c"].startswith(("carro_","Digo","Fundo_lago")) and o["y1"] - o["y0"] > 2.5 and abs((o["pe"][0][0]-o["pe"][2][0])*(o["pe"][0][1]-o["pe"][2][1])) < 4000 and not re.search(r"poste|fio|ramal|arvore|tree|veg|chao|terreno|grama|morro|floresta", o["n"], re.I)]
ax.add_collection(PolyCollection(pol, facecolor="#b9a48c", edgecolor="#7a6650", lw=0.3, alpha=0.8))
F = json.load(open(os.path.join(AQUI, "fios_hoje.json"), encoding="utf-8"))
for f in F:
    xs = [v[0] for v in f["v"]]; ys = [v[1] for v in f["v"]]
    ax.scatter(xs, ys, s=0.3, c="#d0332b" if "Ramal" in f["n"] else "#1f5fbf")
P = json.load(open(os.path.join(AQUI, "cena_energia.json"), encoding="utf-8"))
for p in P:
    if not p["ativo"] or not re.match(r"poste|Poste|PosteEnergia|OF_poste|Praca_redonda", p["nome"]): continue
    ax.plot(p["x"], p["z"], "o", ms=4, c="#111")
ax.set_xlim(-260, 1020); ax.set_ylim(-200, 600); ax.set_aspect("equal")
fig.savefig(os.path.join(AQUI, "previa.png"), bbox_inches="tight")
print(len(pol), "pegadas")
