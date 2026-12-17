# P05: gera p05_fotos.cs com a lista de tomadas (postes da prova). Jogador fica do lado da rua (faixa mais perto), olhando o poste.
import json, numpy as np
p = json.load(open("plano.json")); rt = json.load(open("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json"))
seg = [(np.array(a), np.array(b)) for f in rt["faixas"] for a, b in zip(f["pts"][:-1], f["pts"][1:])]
def para_rua(x, z):
    best = (1e9, None)
    for a, b in seg:
        d = b - a; t = np.clip(np.dot([x, z] - a, d) / max(np.dot(d, d), 1e-9), 0, 1); q = a + d * t; dd = np.linalg.norm(q - [x, z])
        if dd < best[0]: best = (dd, q)
    v = best[1] - [x, z]; n = np.linalg.norm(v); return (v / n if n > 0.3 else np.array([1.0, 0.0])), best[0]
fin = {}
for m in p["movimentos"]: fin[(m["poste"], m["cena"])] = (m["tipo"] if (m["poste"], m["cena"]) not in fin else fin[(m["poste"], m["cena"])][0] + "+" + m["tipo"], m["para"])
alvos = []
for (n, c), (tp, q) in fin.items():
    if "A_" in tp: alvos.append(("caixa_" + n, q))
    elif "B_" in tp: alvos.append(("o12g_" + n, q))
    elif "F_" in tp: alvos.append(("asfalto_" + n, q))
    elif n == "Poste_031": alvos.append(("centro_" + n, q))
alvos += [("D_LN015_RE0403", [-77.54, 5.55, 317.24]), ("D_RE0461_RE0561", [486.2, 0.15, 406.86]), ("C_R1_RE0815", [-20.69, 0.18, 475.16]), ("E_Poste_rua_011", None)]
E = [m for m in p["movimentos"] if m["poste"] == "Poste_rua_011"]
alvos = [(n, q if q else (E[0]["para"] if E else [596.7, 0.1, -54.64])) for n, q in alvos]
L = []
for n, q in alvos:
    v, dr = para_rua(q[0], q[2]); d1 = min(max(dr, 3.0), 6.0)
    pp = np.array([q[0], q[2]]) + v * d1; pl = np.array([q[0], q[2]]) + v * 11.0
    L.append(f'      T("{n}_perto", {pp[0]:.2f}f, {q[1]+1:.2f}f, {pp[1]:.2f}f, {q[0]:.2f}f, {q[2]:.2f}f, 0.42f, 3.5f),')
    L.append(f'      T("{n}_jogador", {pl[0]:.2f}f, {q[1]+1:.2f}f, {pl[1]:.2f}f, {q[0]:.2f}f, {q[2]:.2f}f, 0.16f, 5.5f),')
src = open("p05_fotos_modelo.cs", encoding="utf-8").read().replace("//@TOMADAS@", "\n".join(L))
open("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/p05_fotos.cs", "w", encoding="utf-8").write(src); print(len(L), "tomadas")
