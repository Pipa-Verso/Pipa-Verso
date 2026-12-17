# P05 (2ª passada): jogador debaixo do cabo mais longo que sai do poste (rua), a 7 m, olhando a cruzeta de baixo.
import json, pickle, numpy as np, re
from base_glb import pontas
from asset_mesh import biblioteca
t = pickle.load(open("setores_rede.pkl", "rb")); mp = pickle.load(open("guid_map.pkl", "rb")); p = json.load(open("plano.json"))
fin = {}
for m in p["movimentos"]: fin[(m["poste"], m["cena"])] = m["para"]
alvos = [(f"caixa_{n}", q) for (n, c), q in fin.items() if n != "Poste_27" and any(mm["tipo"] == "A_comcaixa" and mm["poste"] == n for mm in p["movimentos"])]
alvos += [("centro_Poste_031", fin[("Poste_031", "Perto_6_8")])] if ("Poste_031", "Perto_6_8") in fin else []
p2 = json.load(open("plano2.json"))
alvos += [(f"religado_{m['poste']}", m["para"]) for m in p2["movimentos"]]
alvos += [("D_LN015_RE0403", [-77.54, 5.55, 317.24]), ("D_RE0461_RE0561", [486.2, 0.15, 406.86])]
L = {}; ends = []
for o in t:
    if o["cena"].startswith(("Perto", "ReeloCity")) and o["raiz_fio"] and o["malha"]:
        pth = mp[o["malha"][1]]
        if pth not in L: L[pth] = biblioteca(pth)
        e = L[pth].get(o["malha"][0]) or (list(L[pth].values())[0] if len(L[pth]) == 1 else None)
        if not e: continue
        W = e[1] @ o["W"][:3, :3].T + o["W"][:3, 3]; a, b, Lg = pontas(W)
        if Lg > 4: ends.append((a, b, Lg))
linhas = []
for n, q in alvos:
    q = np.array(q, float); melhor = None
    for a, b, Lg in ends:
        for e, o_ in ((a, b), (b, a)):
            if np.linalg.norm((e - q)[[0, 2]]) < 1.5 and (melhor is None or Lg > melhor[1]): melhor = ((o_ - e)[[0, 2]] / np.linalg.norm((o_ - e)[[0, 2]]), Lg)
    v = melhor[0] if melhor else np.array([1.0, 0.0])
    for nome, d, pitch, dist in (("baixo", 6.5, 0.55, 2.5), ("jogador", 12.0, 0.22, 5.0)):
        pp = q[[0, 2]] + v * d
        linhas.append(f'      T("{n}_{nome}", {pp[0]:.2f}f, {q[1]+1:.2f}f, {pp[1]:.2f}f, {q[0]:.2f}f, {q[2]:.2f}f, {pitch}f, {dist}f),')
src = open("p05_fotos_modelo.cs", encoding="utf-8").read().replace("//@TOMADAS@", "\n".join(linhas))
open("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/p05_fotos2.cs", "w", encoding="utf-8").write(src); print(len(linhas))
