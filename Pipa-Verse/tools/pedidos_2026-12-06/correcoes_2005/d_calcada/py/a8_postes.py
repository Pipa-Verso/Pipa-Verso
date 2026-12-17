# hipótese: buracos = pegada de poste/balizador recortada pelo i07b (30/11); o poste saiu depois (02/12 e 06/12)
import pickle, numpy as np, os
AQUI = os.path.dirname(os.path.abspath(__file__))
d = pickle.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/13_postes_arena/cena13.pkl","rb"))
gos, trs = d["gos"], d["trs"]; go2tr = {v[0]: k for k, v in trs.items()}
def W(tr):
    p = np.zeros(3)
    while tr in trs:
        go, pai, lp, r, s = trs[tr]; p = p + np.array(lp); tr = pai   # (sem rotação nos pais da Arena)
    return p
P = []
for go, (nome, ativo) in gos.items():
    if nome.startswith(("Poste", "Baliz")) and go in go2tr:
        w = W(go2tr[go])
        if 185 < w[0] < 555 and -120 < w[2] < 185: P.append((nome, w))
H = pickle.load(open(os.path.join(AQUI, "buracos_antes.pkl"), "rb"))
perto = 0
for h in H:
    c = h.centroid; dd = [(np.hypot(w[0]-c.x, w[2]-c.y), n) for n, w in P]
    if dd and min(dd)[0] < 1.5: perto += 1
print("postes/balizadores na Arena (cena de 02/12):", len(P), "| buracos com poste a <1,5 m:", perto, "de", len(H))
for n, w in sorted(P, key=lambda x: x[1][0])[:12]: print(" ", n, np.round(w, 2))
