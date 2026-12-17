# P05 (F): postes de luz em cima do asfalto da rua -> meio da faixa de calçada mais perto (perpendicular à rua)
import json, numpy as np
exec(open("calcada_perto.py", encoding="utf-8").read().split("res = []")[0])
rt = json.load(open("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json"))
def sup(x, z):
    return superf(x, z, SET + f"Perto_{int(np.floor(x/50))}_{int(np.floor(z/50))}.unity") | superf(x, z, SET + "../ReeloCity.unity")
def direcao_rua(x, z):
    best = (99, None)
    for fx in rt["faixas"]:
        p = np.array(fx["pts"])
        for i in range(len(p) - 1):
            a, b = p[i], p[i + 1]; d = b - a; t = np.clip(np.dot([x, z] - a, d) / max(np.dot(d, d), 1e-9), 0, 1)
            dd = np.linalg.norm(a + d * t - [x, z])
            if dd < best[0]: best = (dd, d / np.linalg.norm(d))
    return best[1]
out = []
for r in json.load(open("luz_perto_faixa_sob.json")):
    if any(e[0].startswith("Calcadas") for e in r["embaixo"]) or not any(e[0] == "Asfalto" or e[0].startswith("Asfalto_c_") for e in r["embaixo"]): continue
    x, z = r["pos"][0], r["pos"][2]; u = direcao_rua(x, z); n = np.array([-u[1], u[0]]); melhor = None
    for sinal in (1, -1):
        faixa = []
        for k in np.arange(0.1, 8.0, 0.1):
            q = np.array([x, z]) + sinal * k * n; s = sup(*q)
            calc = "Calcadas" in s and "Asfalto" not in s
            if calc: faixa.append(k)
            elif faixa: break
        if faixa:
            meio = (faixa[0] + faixa[-1]) / 2
            if melhor is None or faixa[0] < melhor[1]: melhor = (sinal, faixa[0], faixa[-1], meio)
    if melhor:
        sinal, k0, k1, meio = melhor; q = np.array([x, z]) + sinal * meio * n
        out.append(dict(poste=r["poste"], de=r["pos"], para=[round(float(q[0]), 3), r["pos"][1] + 0.05 if False else r["pos"][1], round(float(q[1]), 3)], calcada_de=round(float(k0), 2), calcada_ate=round(float(k1), 2), desl=round(float(meio), 2)))
    else: out.append(dict(poste=r["poste"], de=r["pos"], para=None))
    print(out[-1])
json.dump(out, open("luz_rua_para_calcada.json", "w"), indent=1)
