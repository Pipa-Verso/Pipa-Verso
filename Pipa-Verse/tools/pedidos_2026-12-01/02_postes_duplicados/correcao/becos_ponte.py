# -*- coding: utf-8 -*-
# Item 02 (02/12): LN_041 e LN_043 não têm vão legal direto até a RE. Procura UM poste de energia intermediário (cópia do Poste_RE de
# calçada, como o I08c) a >= 5,5 m de todo poste que fica num ponto válido do ponto_ok do I08c (calçada/canteiro, fora de pista, prédio, árvore, poste), com os dois vãos
# legais pela regra "escada" de becos_plano.py (T12 sem exigir seguir a rua, rampa ≤ 25 %, cabo ≥ 4,5 m do piso, nunca por prédio).
import math, sys
exec(open("becos_plano.py", encoding="utf-8").read().split("out, uni = [], []")[0])
def ok(a, b):
    L = math.dist(a[:2], b[:2])
    if L < 3 or L > 40: return "comprimento"
    g["MODO2"]["ativo"] = False
    return None if g["vao_ok"](a, b) is None else escada(a, b)
import json as _j
FICA = [(p["x"], p["z"]) for p in _j.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/02_postes_duplicados/postes.json"))
        if p["nome"] not in SAI and (not p["nome"].startswith("PosteEnergia_LN") or p["nome"] in BECOS)]
# os postes ornamentais da Laje Nova (malha única, fora do postes.json) que ficam também contam
_col = {tuple(map(float, l.split())) for l in open("ornamentais_colados.txt") if l.strip()}
FICA += [(x, z) for x, z, *_ in _j.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/02_postes_duplicados/ornamentais.json"))
         if min(math.dist((x, z), c) for c in _col) > 0.5]
res = []
for b in ["PosteEnergia_LN_041", "PosteEnergia_LN_043"]:
    A = (P[b]["x"], P[b]["z"], P[b]["y"]); best = None
    for i in range(-27, 28):
        for j in range(-27, 28):
            x, y = A[0] + 1.5 * i, A[1] + 1.5 * j
            if math.dist((x, y), A[:2]) > 40: continue
            if g["ponto_ok"](x, y): continue
            if min(math.dist((x, y), f) for f in FICA) < 5.5: continue   # nada de poste novo colado (< 5,5 m; colado = < 5 m na análise) em poste que fica
            Q = (x, y, g["chao"](x, y))
            if ok(A, Q): continue
            for n, B in RE.items():
                L2 = math.dist(Q[:2], B[:2])
                if L2 > 40 or L2 < 3: continue
                if ok(Q, B): continue
                c = math.dist(A[:2], Q[:2]) + L2
                if best is None or c < best[0]: best = (c, Q, n)
    res.append(f"{b}: " + (f"poste novo em ({best[1][0]:.2f}; {best[1][1]:.2f}; chão {best[1][2]:.2f}) -> {best[2]}  (total {best[0]:.1f} m)" if best else "NENHUM ponto"))
    if best: res.append(f"P|{b}|{best[1][0]:.3f}|{best[1][2]:.3f}|{best[1][1]:.3f}|{best[2]}")
open("becos_ponte.txt", "w", encoding="utf-8").write("\n".join(res) + "\n"); print("\n".join(res))
