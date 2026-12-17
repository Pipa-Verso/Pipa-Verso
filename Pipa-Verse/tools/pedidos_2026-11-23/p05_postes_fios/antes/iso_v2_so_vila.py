# P05 (26/11) — POSTES_ISOLADOR v2, A SECO (sem Unity, sem mexer em Assets): para cada ponta de fio da rede da Vila que termina no tronco,
# escolhe o ponto DENTRO da cruzeta daquele poste (limitado ao comprimento real da cruzeta pela malha, 8 cm de folga da ponta), simula a MESMA
# deformação DEF do remendo (p05_patch_setores.cs: s pela projeção horizontal a0→b0, deslocamento interpolado entre os pontos de controle) e só
# aceita se: ponta nova ≤ 5 cm da malha do poste, ponta acima da cruzeta, e o cabo inteiro a > 0,6 m (horizontal) de qualquer poste em que ele
# não está preso, na faixa de altura do poste. Saída: patch_ops_isolador.txt / plano7_unity.txt / medidas/iso_v2.txt.
import guarda_pesado   # 26/11: não roda com trava/Unity de outro (regra do coordenador)
import io, contextlib, json, collections, numpy as np
from decimal import Decimal, ROUND_HALF_UP
def F2(v): return str(Decimal(repr(float(v))).quantize(Decimal("0.01"), rounding=ROUND_HALF_UP)).replace(".", ",")   # = F2 do C#
CHAVES = {l.split("|")[0] + "|" + l.split("|")[1] for l in open("malhas_P05I.txt", encoding="utf-8") if "|" in l}
src = open("censo_depois.py", encoding="utf-8").read().split("# ---------- censo DEPOIS")[0]
ns = {}
with contextlib.redirect_stdout(io.StringIO()): exec(src, ns)
postes, res, cabos, familia, fixacao, kdp, chaves = ns["postes"], ns["antes_real"], ns["cabos"], ns["familia"], ns["fixacao"], ns["kdp"], ns["chaves"]
from cruzeta import cruzeta as geo   # 26/11: detecção única da cruzeta (laje plana ≥ 1,5 m; sem braço/cabeça da luminária nem caixa)
def deformar(c, ctrl):   # mesma conta do p05_patch_setores.cs
    a0, b0, W = c["a"], c["b"], c["W"]; u = np.array([b0[0] - a0[0], 0, b0[2] - a0[2]]); u /= np.linalg.norm(u); den = max(np.dot(b0 - a0, u), 1e-4)
    s = np.clip((W - a0) @ u / den, 0, 1); xs = sorted(ctrl); d0 = np.array(ctrl.get(0.0, np.zeros(3))); d1 = np.array(ctrl.get(1.0, np.zeros(3)))
    return W + (1 - s)[:, None] * d0 + s[:, None] * d1
presos = collections.defaultdict(set)
for r in res:
    if r["poste"] is not None and r["d"] < 3.0: presos[r["ci"]].add(r["poste"])
def colados(ci, W):
    out = []
    for kk, lst in enumerate(kdp.query_ball_point(W[::3, [0, 2]], 0.6)):
        for j in lst:
            k = chaves[j]
            if k in presos[ci]: continue
            v = postes[k]; y0 = v["o"][1]; ytop = max(P[:, 1].max() for _, P, _ in v["partes"]); w = W[::3][kk]
            if y0 + 0.5 < w[1] < ytop + 0.3: out.append((k.split("@")[0], round(float(np.linalg.norm(w[[0, 2]] - v["o"][[0, 2]])), 2)))
    return sorted(set(out))
G = {}; alvo = collections.defaultdict(list)   # ci -> [(r, g)]
for r in res:
    c = cabos[r["ci"]]
    if r["poste"] is None or c["rf"].startswith("Ramal") or familia(c["rf"]) != "Vila": continue
    k = r["poste"]; G.setdefault(k, geo(postes[k])); g = G[k]
    if g is None or r["e"][1] - g["o"][1] >= g["yc"] - 0.10: continue
    alvo[r["ci"]].append((r, k))
usados = collections.defaultdict(list); ops = []; falhas = []; lin = []
for ci, pontas in alvo.items():
    c = cabos[ci]; escolhas = []
    for r, k in pontas:   # candidatos desta ponta: dentro da cruzeta, lado de onde o cabo vem primeiro
        g = G[k]; e = np.array(r["e"]); outra = c["b"] if r["s"] == 0.0 else c["a"]
        lado = np.sign(np.dot((outra - g["o"])[[0, 2]] - g["tr"], g["u"])) or 1.0
        lim_p, lim_n = g["pmax"] - 0.08, g["pmin"] + 0.08
        offs = [o for o in np.arange(0.25, 1.30, 0.10)]
        cand = [lado * o for o in offs] + [-lado * o for o in offs]
        cand = [o for o in cand if lim_n <= o <= lim_p]
        escolhas.append([(o, np.array([g["o"][0] + g["tr"][0] + g["u"][0] * o, g["o"][1] + g["topo"] + 0.03, g["o"][2] + g["tr"][1] + g["u"][1] * o])) for o in cand])
    ok = None
    import itertools
    for combo in itertools.islice(itertools.product(*escolhas), 400):
        if any(any(abs(o - x) < 0.20 for x in usados[k]) for (o, _), (r, k) in zip(combo, pontas)): continue
        ctrl = {r["s"]: p - np.array(r["e"]) for (o, p), (r, k) in zip(combo, pontas)}
        W2 = deformar(c, ctrl)
        dist = [fixacao(k, np.array(r["e"]) + ctrl[r["s"]])[1] for r, k in pontas]
        if max(dist) > 0.05: continue
        col = colados(ci, W2)
        if col: continue
        ok = (combo, ctrl, dist); break
    if ok is None: falhas.append(c["nome"]); lin.append(f"FALHA {c['nome']} ({c['cena']}): nenhuma posição dentro da cruzeta sem ponta solta ou cabo colado"); continue
    combo, ctrl, dist = ok
    for (o, _), (r, k) in zip(combo, pontas): usados[k].append(o)
    a0 = c["a"].copy(); a0[0] += 0.012   # chave nova no malhas_P05I: o Unity reaproveita a malha se "nome|a0 em F2" já existir (v1: 3 cabos ficaram sem deformar)
    while f"{c['nome']}|{F2(a0[0])},{F2(a0[1])},{F2(a0[2])}" in CHAVES: a0[0] += 0.011
    d = {0.0: ctrl.get(0.0, np.zeros(3)), 1.0: ctrl.get(1.0, np.zeros(3))}
    ops.append(f"DEF|{c['nome']}|{a0[0]:.4f},{a0[1]:.4f},{a0[2]:.4f}|{c['b'][0]:.4f},{c['b'][1]:.4f},{c['b'][2]:.4f}|" + ";".join(f"{s:.4f}:{v[0]:.4f},{v[1]:.4f},{v[2]:.4f}" for s, v in sorted(d.items())))
    lin.append(f"ok {c['nome']} ({c['cena']}): pontas {len(pontas)}, posições {[round(float(o), 2) for (o, _) in combo]} m do tronco, ponta×malha máx {max(dist) * 100:.1f} cm, deslocamento máx {max(np.linalg.norm(v) for v in ctrl.values()):.2f} m")
lin.insert(0, f"v2: {len(alvo)} cabos, {sum(len(p) for p in alvo.values())} pontas no tronco | aceitos {len(ops)} | falhas {len(falhas)} {falhas}")
open("patch_ops_isolador.txt", "w", encoding="utf-8", newline="\n").write("\n".join(ops) + "\n"); open("plano7_unity.txt", "w", encoding="utf-8", newline="\n").write("\n".join(ops) + "\n")
open("medidas/iso_v2.txt", "w", encoding="utf-8").write("\n".join(lin) + "\n"); print("\n".join(lin[:1] + [l for l in lin if l.startswith("FALHA")][:10]))
for n in ("Fios_01_45", "Fios_15_20", "Fios_10_12", "Fios_07_38"): print([l for l in lin if f" {n} " in l][:1])
