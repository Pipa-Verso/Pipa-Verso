# [19/10/2026] Rede elétrica — desenha as 2 plantas vistas de cima:
#   planta_rede_hoje.png  (o que existe na cena salva ReeloCity.unity)
#   planta_rede_nova.png  (proposta de rede_nova.py)
import json, os, re, math, matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.collections import PolyCollection, LineCollection
from matplotlib.lines import Line2D
from matplotlib.patches import Patch, Rectangle, Polygon as MPoly
AQUI = os.path.dirname(os.path.abspath(__file__))
J = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/malha/malha.json", encoding="utf-8"))
R = json.load(open(os.path.join(AQUI, "rede_nova.json"), encoding="utf-8"))
F = json.load(open(os.path.join(AQUI, "fios_hoje.json"), encoding="utf-8"))
X0, X1, Y0, Y1 = -265, 1110, -205, 760
NOMES = {"Vila do Relo": (-2, -18), "Laje Nova": (-120, 395), "Centro": (371, 548), "Arena": (371, 30),
         "Praça do Vento": (771, 40), "Parque Solto": (778, 352)}

def base(titulo, sub):
    fig, ax = plt.subplots(figsize=(40, 18), dpi=100)
    ax.set_facecolor("#e4ebdc"); fig.patch.set_facecolor("white")
    import numpy as np
    d = np.load(os.path.join(AQUI, "altura_grade.npz"))                                   # morro em volta (curvas de nível do terreno do Unity)
    cs = ax.contourf(d["x"], d["y"], d["z"], levels=[2, 8, 16, 24, 32, 40, 50, 70], cmap="Greens", alpha=0.55, zorder=0)
    ax.contour(d["x"], d["y"], d["z"], levels=[8, 16, 24, 32, 40, 50], colors="#6b8a5a", linewidths=0.6, zorder=0)
    ax.text(1000, 735, "morro com mata (curvas a cada 8 m)", fontsize=13, color="#3d5530", ha="right", zorder=1)
    for k, cor in (("Calcadas", "#d3d0c9"), ("Asfalto", "#5b5e63"), ("Canteiros_centrais", "#a6c294"), ("Ilhas_rotatorias", "#a6c294")):
        for kk in [x for x in J if x.startswith(k)]:
            v, t = J[kk]["v"], J[kk]["t"]
            ax.add_collection(PolyCollection([[(v[a][0], v[a][1]) for a in tri] for tri in t], facecolor=cor, edgecolor=cor, lw=0.2, zorder=1))
    ax.add_collection(PolyCollection([p[0] for p in R["predios"]], facecolor="#c8b7a2", edgecolor="#8a7560", lw=0.4, zorder=2))
    for n, (x, y) in NOMES.items():
        ax.text(x, y, n.upper(), fontsize=20, weight="bold", color="#3b3b3b", ha="center", va="center", zorder=9,
                bbox=dict(boxstyle="round,pad=0.3", fc="white", ec="none", alpha=0.75))
    ax.set_xlim(X0, X1); ax.set_ylim(Y0, Y1); ax.set_aspect("equal")
    ax.set_xticks(range(-200, 1101, 100)); ax.set_yticks(range(-200, 751, 100)); ax.tick_params(labelsize=10, colors="#777")
    ax.grid(color="#ffffff", lw=0.4, alpha=0.5)
    ax.set_title(titulo, fontsize=30, weight="bold", loc="left", pad=40)
    ax.text(0, 1.012, sub, transform=ax.transAxes, fontsize=16, color="#555")
    # escala + norte
    ax.plot([960, 1060], [-185, -185], c="k", lw=4, zorder=9); ax.text(1010, -177, "100 m", ha="center", fontsize=14, zorder=9)
    ax.annotate("N", xy=(1080, -120), xytext=(1080, -185), ha="center", fontsize=20, weight="bold", arrowprops=dict(arrowstyle="-|>", lw=3, color="k"), zorder=9)
    return fig, ax

def quadro(ax, linhas, x=1040, y=590):
    ax.text(1.01, 1.0, "\n".join(linhas), fontsize=14, va="top", family="DejaVu Sans", zorder=10, transform=ax.transAxes,
            bbox=dict(boxstyle="round,pad=0.6", fc="white", ec="#999", alpha=0.95))

# ===================== HOJE =====================
fig, ax = base("Reelo City — rede elétrica HOJE", "Lido da cena salva ReeloCity.unity (19/10/2026 17h10). Coordenadas em metros (X leste, Z norte do Unity).")
E = R["existentes"]
def grupo(p):
    if p["tipo"] == "energia": return "energia"
    return "luz" if p["ativo"] else "desligado"
for f in F:
    xs = [v[0] for v in f["v"]]; ys = [v[1] for v in f["v"]]
    ram = "Ramal" in f["n"]
    ax.scatter(xs, ys, s=0.6 if ram else 1.2, c="#e2482f" if ram else "#1c5fd0", zorder=4, linewidths=0)
for g, cor, m, ms in (("luz", "#f2b705", "o", 7), ("desligado", "#9a9a9a", "x", 7), ("energia", "#0a2a66", "o", 8)):
    pts = [(p["x"], p["y"]) for p in E if grupo(p) == g and (g != "energia" or p["ativo"])]
    if pts: ax.plot(*zip(*pts), m, c=cor, ms=ms, mec="#333" if m == "o" else cor, mew=0.6, zorder=5, ls="none")
# contagem por bairro
def bairro(c):
    for b in ("Vila", "LajeNova", "Centro", "Arena", "Praca", "Parque"):
        if "Bairro_" + b in c: return b
    return "fora"
from collections import Counter
cnt = Counter((bairro(p["caminho"]), grupo(p)) for p in E if p["ativo"] or grupo(p) == "desligado")
nf = Counter(bairro(f["c"]) + ("_ramal" if "Ramal" in f["n"] else "_fio") for f in F)
def ln(b, nome):
    return f"{nome:<12} {cnt[(b,'energia')]:>3} postes c/ fio · {nf[b+'_fio']:>3} vãos de fio · {nf[b+'_ramal']:>3} ramais · {cnt[(b,'luz')]:>3} só luz · {cnt[(b,'desligado')]:>2} deslig."
quadro(ax, ["O QUE EXISTE HOJE",
            ln("Vila", "Vila"), ln("LajeNova", "Laje Nova"), ln("Centro", "Centro"), ln("Arena", "Arena"), ln("Praca", "Praça"), ln("Parque", "Parque"),
            "Avenidas (Perimetral, Central, Oeste, Leste) e as 712 casas novas: NENHUM poste, NENHUM fio",
            "Não existe: subestação, linha de transmissão, alimentador 13,8 kV, ligação entre bairros",
            "A Vila e a Laje Nova são 2 redes isoladas, sem de onde vir a energia"])
ax.legend(handles=[Line2D([], [], marker="o", ls="none", c="#0a2a66", ms=10, label="poste de energia (com fios)"),
                   Line2D([], [], marker="o", ls="none", c="#f2b705", mec="#333", ms=10, label="poste só de iluminação (sem fio)"),
                   Line2D([], [], marker="x", ls="none", c="#9a9a9a", ms=10, label="poste desligado na cena"),
                   Line2D([], [], c="#1c5fd0", lw=3, label="fio de rede (BT + telefone)"),
                   Line2D([], [], c="#e2482f", lw=2, label="ramal até a casa"),
                   Patch(fc="#c8b7a2", ec="#8a7560", label="prédio / casa")], loc="lower left", bbox_to_anchor=(1.01, 0.0), fontsize=14, framealpha=0.95)
# marca as áreas sem rede
for (x, y, t) in ((-10, 520, "casas novas: sem rede"), (-20, 150, "casas novas: sem rede"), (-165, -40, "sem rede"),
                  (780, 120, "casas: sem rede"), (780, -70, "casas: sem rede"), (930, 520, "casas: sem rede")):
    ax.text(x, y, t, fontsize=13, color="#b3261e", weight="bold", ha="center", zorder=9, bbox=dict(fc="white", ec="#b3261e", alpha=0.8, boxstyle="round"))
fig.savefig(os.path.join(AQUI, "planta_rede_hoje.png"), bbox_inches="tight"); plt.close(fig)

# ===================== NOVA =====================
fig, ax = base("Reelo City — rede elétrica NOVA (proposta)", "LT 138 kV → Subestação Reelo 138/13,8 kV → 4 alimentadores 13,8 kV → transformadores → rede BT 127/220 V → ramal em cada casa")
P = R["postes"]; XY = [(p["x"], p["y"]) for p in P]
COR_AL = {"AL-01 Vila/Arena oeste": "#d1495b", "AL-02 Laje Nova/Centro": "#7b2cbf", "AL-03 Parque/Leste": "#00798c", "AL-04 Praça/Arena": "#edae49"}
# alimentador de cada vão MT: o setor do trafo mais longe que ele alimenta (desce da SE)
import heapq
from collections import defaultdict
adj = defaultdict(list)
for a, b, t, *_ in R["vaos"]:
    if t == "MT": adj[a].append(b); adj[b].append(a)
ent = R["entrada"]; pai = {ent: None}; fila = [ent]
while fila:
    u = fila.pop()
    for v in adj[u]:
        if v not in pai: pai[v] = u; fila.append(v)
al_vao = {(min(v[0], v[1]), max(v[0], v[1])): v[3] for v in R["vaos"] if len(v) > 3 and v[3]}
# rede existente mantida (cinza claro)
for f in F:
    xs = [v[0] for v in f["v"]]; ys = [v[1] for v in f["v"]]
    ax.scatter(xs, ys, s=0.6, c="#8fa8d6" if "Ramal" not in f["n"] else "#f0a493", zorder=3, linewidths=0)
# ramais
ax.add_collection(LineCollection([[XY[r["de"]], r["ate"]] for r in R["ramais"]], colors=["#e2482f" if not r["grande"] else "#7a0000" for r in R["ramais"]], linewidths=[0.6 if not r["grande"] else 1.6 for r in R["ramais"]], zorder=4))
# BT
ax.add_collection(LineCollection([[XY[a], XY[b]] for a, b, t, *_ in R["vaos"] if t == "BT"], colors="#1c5fd0", linewidths=1.3, zorder=5))
# MT por alimentador
segs, cores = [], []
for a, b, t, *_ in R["vaos"]:
    if t != "MT": continue
    segs.append([XY[a], XY[b]]); cores.append(COR_AL.get(al_vao.get((min(a, b), max(a, b))), "#444"))
ax.add_collection(LineCollection(segs, colors=cores, linewidths=4.0, zorder=6))
# ligações das redes antigas
for l in R["ligacoes_existentes"]:
    ax.plot([XY[l["de"]][0], l["ate"][0]], [XY[l["de"]][1], l["ate"][1]], c="#111", lw=3, ls=(0, (2, 1)), zorder=7)
# postes, trafos
ax.plot([x for x, y in XY], [y for x, y in XY], "o", c="#111", ms=3.2, zorder=7, ls="none")
ax.plot([XY[t][0] for t in R["trafos"]], [XY[t][1] for t in R["trafos"]], "s", c="#ffd23f", mec="#111", mew=1.2, ms=9, zorder=8, ls="none")
# luz existente que continua (decorativa de praça/parque/arena)
luz = [(p["x"], p["y"]) for p in R["existentes"] if p["tipo"] == "luz" and p["ativo"]]
ax.plot(*zip(*luz), "o", c="#f2b705", mec="#777", mew=0.4, ms=4, zorder=4, ls="none", alpha=0.7)
# SE + LT
sx, sy = R["SE"]
ax.add_patch(Rectangle((sx - 30, sy - 22), 60, 44, fc="#ececec", ec="#111", lw=2.5, zorder=8, hatch="//"))
ax.text(sx + 150, sy - 5, "SUBESTAÇÃO REELO\n138/13,8 kV · 2 trafos de 25 MVA", ha="center", fontsize=14, weight="bold", zorder=9,
        bbox=dict(fc="white", ec="#111", boxstyle="round"))
lt = R["LT"] + [(sx + 30, sy + 14)]
ax.plot(*zip(*lt), c="#ff7b00", lw=3, zorder=7)
for (x, y) in R["LT"]:
    ax.add_patch(MPoly([(x - 9, y - 8), (x + 9, y - 8), (x, y + 10)], closed=True, fc="#ff7b00", ec="#111", lw=1.5, zorder=8))
ax.text(650, 690, "Linha de transmissão 138 kV\n(vem de fora do mapa) — torres treliçadas 32–38 m, vão ~130 m", fontsize=13, ha="right", zorder=9, bbox=dict(fc="white", ec="#ff7b00", boxstyle="round"))
# saída dos alimentadores: cabo subterrâneo da SE até o 1º poste de cada um
for al, i in R["saidas"].items():
    ax.plot([sx - 20 + 12 * list(R["saidas"]).index(al), XY[i][0]], [sy - 22, XY[i][1]], c=COR_AL[al], lw=4, ls=(0, (1.5, 1)), zorder=7)
# ramais subterrâneos (prédios no miolo do parque/arena, longe da rua)
for s_ in R["subterraneos"]:
    ax.plot([XY[s_["de"]][0], s_["ate"][0]], [XY[s_["de"]][1], s_["ate"][1]], c="#7a0000", lw=1.6, ls=(0, (3, 2)), zorder=4)
nmt = sum(1 for v in R["vaos"] if v[2] == "MT"); nbt = sum(1 for v in R["vaos"] if v[2] == "BT")
km = lambda t: sum(math.dist(XY[a], XY[b]) for a, b, tt, *_ in R["vaos"] if tt == t) / 1000
quadro(ax, ["REDE NOVA (proposta)",
            f"Postes novos de concreto: {len(P)}  (vão máx. 35 m; avenidas: no canteiro central, MT + 2 luminárias)",
            f"Primária 13,8 kV: {nmt} vãos · {km('MT'):.1f} km, 4 alimentadores saindo da subestação",
            f"Secundária BT 127/220 V: {nbt} vãos · {km('BT'):.1f} km (cabo multiplexado + fibra/telefone embaixo)",
            f"Transformadores de poste: {len(R['trafos'])}  ({len(R['grandes'])} grandes consumidores com trafo próprio)",
            f"Ramais novos até as casas: {len(R['ramais'])}  (máx. 30 m)",
            "Vila e Laje Nova: rede de hoje MANTIDA e ligada à nova (traço preto)",
            f"Linha de transmissão: {len(R['LT'])} torres até a subestação",
            f"Postes intermediários (casas longe da rua): {len(R['intermediarios'])}",
            f"Ramais subterrâneos (miolo do parque/arena, longe da rua): {len(R['subterraneos'])}",
            "Postes de luz decorativos de praça/parque/arena: ficam, alimentados por baixo da terra"], x=1040, y=590)
ax.legend(handles=[Line2D([], [], c="#ff7b00", lw=4, label="linha de transmissão 138 kV + torre ▲"),
                   Patch(fc="#ececec", ec="#111", hatch="//", label="subestação 138/13,8 kV"),
                   *[Line2D([], [], c=c, lw=5, label=f"primária 13,8 kV — {n}") for n, c in COR_AL.items()],
                   Line2D([], [], c="#1c5fd0", lw=2, label="secundária BT 127/220 V"),
                   Line2D([], [], c="#e2482f", lw=1.5, label="ramal até a casa (grosso escuro = grande consumidor)"),
                   Line2D([], [], c="#7a0000", lw=2, ls=(0, (3, 2)), label="ramal subterrâneo"),
                   Line2D([], [], marker="o", ls="none", c="#111", ms=6, label="poste novo de concreto"),
                   Line2D([], [], marker="s", ls="none", c="#ffd23f", mec="#111", ms=11, label="transformador no poste"),
                   Line2D([], [], marker="o", ls="none", c="#f2b705", mec="#777", ms=7, label="poste de luz decorativo que já existe (fica)"),
                   Line2D([], [], c="#8fa8d6", lw=3, label="rede de hoje da Vila / Laje Nova (mantida)")],
          loc="lower left", bbox_to_anchor=(1.01, 0.0), fontsize=13, framealpha=0.95)
fig.savefig(os.path.join(AQUI, "planta_rede_nova.png"), bbox_inches="tight"); plt.close(fig)
print("ok")
