# P05: ensaio a seco de um arquivo de operações DEF sobre a rede INTEIRA lida das cenas de setor (sem Unity): aplica a mesma conta do
# p05_patch_setores.cs (casamento pelas pontas ≤ 25 cm, s pela projeção horizontal a0→b0) e refaz o censo: pontas no tronco (Vila),
# pontas > 5 cm da malha do poste (RE/Vila/LN) e cabos colados em poste onde não estão presos. Uso: python sim_ops.py <ops.txt> <rótulo>
import guarda_pesado   # 26/11: não roda com trava/Unity de outro (regra do coordenador)
import io, contextlib, sys, collections, numpy as np
src = open("censo_depois.py", encoding="utf-8").read().split("# ---------- censo DEPOIS")[0]
ns = {}
with contextlib.redirect_stdout(io.StringIO()): exec(src, ns)
postes, res, cabos, familia, fixacao, kdp, chaves = ns["postes"], ns["antes_real"], ns["cabos"], ns["familia"], ns["fixacao"], ns["kdp"], ns["chaves"]
V = lambda s: np.array([float(x) for x in s.split(",")])
ops = [l.split("|") for l in open(sys.argv[1], encoding="utf-8") if l.startswith("DEF|")]
from decimal import Decimal, ROUND_HALF_UP
F2 = lambda v: str(Decimal(repr(float(v))).quantize(Decimal("0.01"), rounding=ROUND_HALF_UP)).replace(".", ",")
CHAVES = {l.split("|")[0] + "|" + l.split("|")[1] for l in open(sys.argv[3] if len(sys.argv) > 3 else "malhas_P05I.txt", encoding="utf-8") if "|" in l}
aplicadas = 0; nao = []; reaproveitadas = []
for o in ops:
    nome, a0, b0 = o[1], V(o[2]), V(o[3]); ctrl = {float(x.split(":")[0]): V(x.split(":")[1]) for x in o[4].split(";")}
    achou = False
    if f"{nome}|{F2(a0[0])},{F2(a0[1])},{F2(a0[2])}" in CHAVES: reaproveitadas.append(nome); continue   # como o p05_patch_setores.cs: malha velha, sem deformar
    for c in cabos:
        if c["nome"] != nome: continue
        if min(np.linalg.norm(c["a"] - a0) + np.linalg.norm(c["b"] - b0), np.linalg.norm(c["a"] - b0) + np.linalg.norm(c["b"] - a0)) > 0.25: continue
        u = np.array([b0[0] - a0[0], 0, b0[2] - a0[2]]); u /= np.linalg.norm(u); den = max(np.dot(b0 - a0, u), 1e-4)
        s = np.clip((c["W"] - a0) @ u / den, 0, 1); c["W"] = c["W"] + __import__("def_trechos").deslocamentos(s, ctrl)
        c["a"], c["b"], c["L"] = ns["pontas"](c["W"])   # pontas recalculadas da malha deformada, como o censo faz (base_glb.pontas)
        achou = True; aplicadas += 1
    if not achou: nao.append(nome)
with contextlib.redirect_stdout(io.StringIO()): res2 = ns["medir_pontas"](cabos)
from cruzeta import cruzeta as _cz
def yc_baixa(v):
    g = _cz(v); return g['yc'] if g else None
yc = {}; tronco = []; acima = collections.Counter(); tot = collections.Counter(); piores = []
for r in res2:
    if r["poste"] is None: continue
    c = cabos[r["ci"]]; fam = familia(c["rf"]); tot[fam] += 1
    if r["d"] > 0.05: acima[fam] += 1; piores.append((round(r["d"] * 100, 1), c["nome"], str(r["poste"]).split("@")[0]))
    if fam in ("Vila", "LajeNova") and not c["rf"].startswith("Ramal"):
        k = r["poste"]; yc.setdefault(k, yc_baixa(postes[k]))
        if yc[k] is not None and r["e"][1] - postes[k]["o"][1] < yc[k] - 0.10: tronco.append((fam, c["nome"], c["cena"], str(k).split("@")[0], round(float(r["e"][1] - postes[k]["o"][1]), 2)))
presos = collections.defaultdict(set)
for r in res2:
    if r["poste"] is not None and r["d"] < 3.0: presos[r["ci"]].add(r["poste"])
com_rede = set(p for v in presos.values() for p in v)
fxd = ns.get("fxd", {}); fixacao_ = fixacao
from scipy.spatial import cKDTree
exec(compile("""def toca_fixacao(k, W):
    if k in fxd: return float(cKDTree(W).query(fxd[k])[0].min())
    sub = W[np.linalg.norm(W[:, [0, 2]] - postes[k]["o"][[0, 2]], axis=1) < 2.0]
    if not len(sub): return 9e9
    return min(fixacao(k, p)[1] for p in sub[:: max(1, len(sub) // 40)])
""", "toca", "exec"), {**ns, "cKDTree": cKDTree, "np": np}, ns); toca = ns["toca_fixacao"]
col = set()
for ci, c in enumerate(cabos):
    W = c["W"][:: max(1, len(c["W"]) // 400)]
    for kk, lst in enumerate(kdp.query_ball_point(W[:, [0, 2]], 0.6)):
        for j in lst:
            k = chaves[j]
            if k in presos[ci]: continue
            v = postes[k]; y0 = v["o"][1]; ytop = max(P[:, 1].max() for _, P, _ in v["partes"])
            if not (y0 + 0.5 < W[kk, 1] < ytop + 0.3): continue
            d = float(np.linalg.norm(W[kk, [0, 2]] - v["o"][[0, 2]]))
            if k in com_rede and (d >= 0.6 or (toca and toca(k, c["W"]) <= 0.06)): continue
            col.add((c["nome"], str(k).split("@")[0]))
lin = [f"{sys.argv[2]}: operações {len(ops)}, cabos deformados {aplicadas}, sem casamento {nao[:5]}, chave repetida (malha velha reaproveitada, NÃO deforma) {reaproveitadas}",
       f"  pontas abaixo da cruzeta (fio da rede): Vila {sum(1 for x in tronco if x[0] == 'Vila')}, Laje Nova {sum(1 for x in tronco if x[0] == 'LajeNova')} {tronco[:6]}",
       f"  pontas > 5 cm do poste: " + ", ".join(f"{k} {acima[k]} de {tot[k]}" for k in ("RE", "Vila", "LajeNova")) + f" | piores {sorted(piores, reverse=True)[:4]}",
       f"  cabos colados (a < 0,6 m de poste onde não estão presos): {len(col)} {sorted(col)[:6]}"]
open("medidas/sim_ops.txt", "a", encoding="utf-8").write("\n".join(lin) + "\n"); print("\n".join(lin))
# por setor (cena Perto): pontas abaixo da cruzeta, pontas > 5 cm e cabos colados — medidas/iso_setores_<rótulo>.txt
import re as _re
_cena = {c["nome"]: c["cena"] for c in cabos}; _ps = collections.Counter(); _pt = collections.Counter(); _pc = collections.Counter()
for x in tronco: _ps[x[2]] += 1
for d_, n_, p_ in piores: _pt[_cena.get(n_, "?")] += 1
for n_, p_ in col: _pc[_cena.get(n_, "?")] += 1
_rot = _re.sub(r"[^A-Za-z0-9_]+", "_", sys.argv[2])[:40]
open(f"medidas/iso_setores_{_rot}.txt", "w", encoding="utf-8").write("setor;abaixo_da_cruzeta;acima_5cm;colados\n" + "".join(f"{c};{_ps[c]};{_pt[c]};{_pc[c]}\n" for c in sorted(set(_ps) | set(_pt) | set(_pc))))
