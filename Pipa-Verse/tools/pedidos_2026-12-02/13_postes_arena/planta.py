# Item 13: planta (x,z) dos postes de luz da Arena e dos postes RE + vãos RE em volta
import pickle, re, json, numpy as np, matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
SR = pickle.load(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/setores_rede.pkl", "rb"))
L = json.load(open("postes_luz.json", encoding="utf-8"))
fig, ax = plt.subplots(figsize=(18, 14))
for o in SR:
    if not o["cena"].startswith("Perto"): continue
    x, z = o["W"][0,3], o["W"][2,3]
    if not (150 < x < 600 and -160 < z < 220): continue
    if re.match(r"^Poste_RE_\d{4}$", o["nome"]):
        ax.plot(x, z, "ks", ms=5); ax.annotate(o["nome"][-4:], (x, z), fontsize=6, color="k")
for l in L:
    if not (150 < l["x"] < 600 and -160 < l["z"] < 220): continue
    cor = "r" if "Arena" in l["caminho"] else "b"
    ax.plot(l["x"], l["z"], "o", color=cor, ms=5); ax.annotate(l["nome"].replace("Poste_",""), (l["x"], l["z"]), fontsize=7, color=cor, xytext=(3,-8), textcoords="offset points")
ax.set_aspect("equal"); ax.grid(alpha=.3); ax.set_title("Arena: vermelho = Poste_N (Bairro_Arena/Mobiliario), azul = outros de luz, preto = Poste_RE")
plt.savefig("planta_arena_hoje.png", dpi=90, bbox_inches="tight")
print(SR[0].keys())
