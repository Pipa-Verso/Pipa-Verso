# P05: aplica um arquivo de operações DEF (mesma conta do p05_patch_setores.cs) sobre uma lista de cabos {nome, W} — para gerar e conferir
# os obstáculos de pipa com os fios como ficarão depois do remendo. Chave repetida no malhas_P05I = o Unity não deforma (imitado aqui).
import numpy as np
from decimal import Decimal, ROUND_HALF_UP
from base_glb import pontas
F2 = lambda v: str(Decimal(repr(float(v))).quantize(Decimal("0.01"), rounding=ROUND_HALF_UP)).replace(".", ",")
def aplicar(cabos, arq, mapa="malhas_P05I.txt"):
    V = lambda s: np.array([float(x) for x in s.split(",")])
    chaves = {l.split("|")[0] + "|" + l.split("|")[1] for l in open(mapa, encoding="utf-8") if "|" in l}
    n = 0
    for l in open(arq, encoding="utf-8"):
        if not l.startswith("DEF|"): continue
        o = l.strip().split("|"); nome, a0, b0 = o[1], V(o[2]), V(o[3]); ctrl = {float(x.split(":")[0]): V(x.split(":")[1]) for x in o[4].split(";")}
        if f"{nome}|{F2(a0[0])},{F2(a0[1])},{F2(a0[2])}" in chaves: continue
        u = np.array([b0[0] - a0[0], 0, b0[2] - a0[2]]); u /= np.linalg.norm(u); den = max(np.dot(b0 - a0, u), 1e-4)
        for c in cabos:
            if c["nome"] != nome: continue
            a, b, _ = pontas(c["W"])
            if min(np.linalg.norm(a - a0) + np.linalg.norm(b - b0), np.linalg.norm(a - b0) + np.linalg.norm(b - a0)) > 0.25: continue
            s = np.clip((c["W"] - a0) @ u / den, 0, 1); c["W"] = c["W"] + __import__("def_trechos").deslocamentos(s, ctrl); n += 1
    return n
