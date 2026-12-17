# P05 (26/11) — POSTES_ISOLADOR v2, A SECO (sem Unity, sem mexer em Assets): para cada ponta de fio da rede da Vila E da Laje Nova que termina abaixo da cruzeta,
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
from def_trechos import deslocamentos
def deformar(c, ctrl):   # mesma conta do p05_patch_setores.cs, por trechos
    a0, b0, W = c["a"], c["b"], c["W"]; u = np.array([b0[0] - a0[0], 0, b0[2] - a0[2]]); u /= np.linalg.norm(u); den = max(np.dot(b0 - a0, u), 1e-4)
    s = np.clip((W - a0) @ u / den, 0, 1); return W + deslocamentos(s, ctrl)
def s_de(c, P):
    a0, b0 = c["a"], c["b"]; u = np.array([b0[0] - a0[0], 0, b0[2] - a0[2]]); u /= np.linalg.norm(u); return float(np.clip(np.dot(P - a0, u) / max(np.dot(b0 - a0, u), 1e-4), 0, 1))
presos = collections.defaultdict(set)
for r in res:
    if r["poste"] is not None and r["d"] < 3.0: presos[r["ci"]].add(r["poste"])
from scipy.spatial import cKDTree
fxd = ns.get("fxd", {})
def toca_fixacao(k, W):
    if k in fxd: return float(cKDTree(W).query(fxd[k])[0].min())
    sub = W[np.linalg.norm(W[:, [0, 2]] - postes[k]["o"][[0, 2]], axis=1) < 2.0]
    if not len(sub): return 9e9
    return min(fixacao(k, p)[1] for p in sub[:: max(1, len(sub) // 40)])
com_rede = set(p for v in presos.values() for p in v)
def colados(ci, W):   # 26/11 02:00: MESMO critério do censo oficial (censo_depois.py / sim_ops.py), vértices densos (//400)
    out = []; W_ = W[:: max(1, len(W) // 400)]
    for kk, lst in enumerate(kdp.query_ball_point(W_[:, [0, 2]], 0.6)):
        for j in lst:
            k = chaves[j]
            if k in presos[ci]: continue
            v = postes[k]; y0 = v["o"][1]; ytop = max(P[:, 1].max() for _, P, _ in v["partes"])
            if not (y0 + 0.5 < W_[kk, 1] < ytop + 0.3): continue
            d = float(np.linalg.norm(W_[kk, [0, 2]] - v["o"][[0, 2]]))
            if k in com_rede and (d >= 0.6 or toca_fixacao(k, W) <= 0.06): continue
            out.append((k.split("@")[0], round(d, 2)))
    return sorted(set(out))
G = {}; alvo = collections.defaultdict(list)   # ci -> [(r, g)]
for r in res:
    c = cabos[r["ci"]]
    if r["poste"] is None or c["rf"].startswith("Ramal") or familia(c["rf"]) not in ("Vila", "LajeNova"): continue   # 26/11 01:50: Vila e Laje Nova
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
        offs = [o for o in np.arange(0.20, 1.40, 0.05)]
        cand = [lado * o for o in offs] + [-lado * o for o in offs]
        cand = [o for o in cand if lim_n <= o <= lim_p]
        escolhas.append([(o, np.array([g["o"][0] + g["tr"][0] + g["u"][0] * o, g["o"][1] + g["topo"] + 0.03, g["o"][2] + g["tr"][1] + g["u"][1] * o])) for o in cand])
    ok = None
    import itertools
    for combo in itertools.islice(itertools.product(*escolhas), 3000):
        if any(any(abs(o - x) < 0.20 for x in usados[k]) for (o, _), (r, k) in zip(combo, pontas)): continue
        ctrl = {r["s"]: p - np.array(r["e"]) for (o, p), (r, k) in zip(combo, pontas)}
        W2 = deformar(c, ctrl)
        dist = [fixacao(k, np.array(r["e"]) + ctrl[r["s"]])[1] for r, k in pontas]
        if max(dist) > 0.05: continue
        col = colados(ci, W2)
        if col: continue
        ok = (combo, ctrl, dist); break
    if ok is None:   # 2ª tentativa: segura parado o trecho do vão perto dos postes em que ele raspa (controle d = 0 nesse s, ±0,04)
        for combo in itertools.islice(itertools.product(*escolhas), 600):
            if any(any(abs(o - x) < 0.20 for x in usados[k]) for (o, _), (r, k) in zip(combo, pontas)): continue
            ctrl = {r["s"]: p - np.array(r["e"]) for (o, p), (r, k) in zip(combo, pontas)}
            dist = [fixacao(k, np.array(r["e"]) + ctrl[r["s"]])[1] for r, k in pontas]
            if max(dist) > 0.05: continue
            col = colados(ci, deformar(c, ctrl)); fixos = {}
            for _ in range(3):
                if not col: break
                for pn, _d in col:
                    kk = [k for k in postes if k.split("@")[0] == pn]; P_ = postes[kk[0]]["o"] if kk else None
                    if P_ is None: continue
                    sp = s_de(c, P_)
                    if 0.06 < sp < 0.94: fixos[round(sp - 0.04, 4)] = np.zeros(3); fixos[round(sp + 0.04, 4)] = np.zeros(3)
                col = colados(ci, deformar(c, {**ctrl, **fixos}))
            if not col and fixos: ok = (combo, {**ctrl, **fixos}, dist); break
    if ok is None: falhas.append(c["nome"]); lin.append(f"FALHA {c['nome']} ({c['cena']}): nenhuma posição dentro da cruzeta sem ponta solta ou cabo colado"); continue
    combo, ctrl, dist = ok
    for (o, _), (r, k) in zip(combo, pontas): usados[k].append(o)
    a0 = c["a"].copy(); a0[0] += 0.012   # chave nova no malhas_P05I: o Unity reaproveita a malha se "nome|a0 em F2" já existir (v1: 3 cabos ficaram sem deformar)
    while f"{c['nome']}|{F2(a0[0])},{F2(a0[1])},{F2(a0[2])}" in CHAVES: a0[0] += 0.011
    d = dict(ctrl); d.setdefault(0.0, np.zeros(3)); d.setdefault(1.0, np.zeros(3))
    ops.append(f"DEF|{c['nome']}|{a0[0]:.4f},{a0[1]:.4f},{a0[2]:.4f}|{c['b'][0]:.4f},{c['b'][1]:.4f},{c['b'][2]:.4f}|" + ";".join(f"{s:.4f}:{v[0]:.4f},{v[1]:.4f},{v[2]:.4f}" for s, v in sorted(d.items())))
    lin.append(f"ok {c['nome']} ({c['cena']}): pontas {len(pontas)}, posições {[round(float(o), 2) for (o, _) in combo]} m do tronco, ponta×malha máx {max(dist) * 100:.1f} cm, deslocamento máx {max(np.linalg.norm(v) for v in ctrl.values()):.2f} m")
lin.insert(0, f"v2: {len(alvo)} cabos, {sum(len(p) for p in alvo.values())} pontas no tronco | aceitos {len(ops)} | falhas {len(falhas)} {falhas}")
open("patch_ops_isolador.txt", "w", encoding="utf-8", newline="\n").write("\n".join(ops) + "\n"); open("plano7_unity.txt", "w", encoding="utf-8", newline="\n").write("\n".join(ops) + "\n")
open("medidas/iso_v2.txt", "w", encoding="utf-8").write("\n".join(lin) + "\n"); print("\n".join(lin[:1] + [l for l in lin if l.startswith("FALHA")][:10]))
for n in ("Fios_01_45", "Fios_15_20", "Fios_10_12", "Fios_07_38"): print([l for l in lin if f" {n} " in l][:1])
