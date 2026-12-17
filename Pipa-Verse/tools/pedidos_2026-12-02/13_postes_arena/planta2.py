# Item 13: planta com asfalto/calçadas da Arena (malhas .asset lidas do disco) + postes
import re, pickle, json, numpy as np, matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
from base02 import *
def verts(f):
    t = open(f, encoding="utf-8").read(); vd = t[t.index("m_VertexData:"):]
    n = int(re.search(r"m_VertexCount: (\d+)", vd).group(1))
    ch = re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", vd)
    stride = max(int(o) + int(d) * 4 for s, o, fm, d in ch if s == "0" and int(d) > 0)
    hx = re.search(r"_typelessdata: ([0-9a-f]+)", vd).group(1); b = bytes.fromhex(hx)
    a = np.frombuffer(b[:n * stride], dtype=np.uint8).reshape(n, stride)[:, :12].copy().view(np.float32).reshape(n, 3)
    return a
R = U + "Assets/PipaVerse/Cenario/ReeloCity/"
objs = {"Rua_asfalto": (R + "Recortes/Bairro_Arena_Rua_asfalto.asset", "0.3"), "Calcada_interna.001": (R + "Recortes/Bairro_Arena_Calcada_interna_001.asset", "#d9a"), "Calcada_externa.001": (R + "MalhaViaria/Calcada_externa_T1.asset", "#ad9")}
W = {}
for ti in trs:
    p = caminho(ti)
    for k in objs:
        if p == "ReeloCityBairros/Bairro_Arena/" + k: W[k] = mundo(ti)
SR = pickle.load(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/setores_rede.pkl", "rb"))
L = json.load(open("postes_luz.json", encoding="utf-8"))
for nome, box in (("planta_arena_ruas.png", (150, 600, -160, 220)), ("planta_arena_norte.png", (280, 480, 100, 190)), ("planta_arena_oeste.png", (180, 280, -100, 110))):
    fig, ax = plt.subplots(figsize=(18, 14))
    for k, (f, cor) in objs.items():
        v = verts(f); v = np.c_[v, np.ones(len(v))] @ W[k].T
        ax.plot(v[:, 0], v[:, 2], ".", color=cor, ms=1.5)
    for o in SR:
        if o["cena"].startswith("Perto") and re.match(r"^Poste_RE_\d{4}$", o["nome"]):
            x, z = o["W"][0, 3], o["W"][2, 3]
            if box[0] < x < box[1] and box[2] < z < box[3]: ax.plot(x, z, "ks", ms=7); ax.annotate(o["nome"][-4:], (x, z), fontsize=8)
    for l in L:
        if box[0] < l["x"] < box[1] and box[2] < l["z"] < box[3]:
            c = "r" if "Arena" in l["caminho"] else "b"; ax.plot(l["x"], l["z"], "o", color=c, ms=7); ax.annotate(l["nome"].replace("Poste_", ""), (l["x"], l["z"]), color=c, fontsize=8, xytext=(3, -9), textcoords="offset points")
    ax.set_xlim(box[0], box[1]); ax.set_ylim(box[2], box[3]); ax.set_aspect("equal"); ax.grid(alpha=.3)
    ax.set_title("cinza=asfalto, rosa=calçada interna, verde=calçada externa; preto=Poste_RE, vermelho=Poste_N Arena")
    plt.savefig(nome, dpi=80, bbox_inches="tight"); plt.close()
