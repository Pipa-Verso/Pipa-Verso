# P05 (24/11, sem Unity): simula NO DISCO os passos H (7 postes de luz) + I (postes no ar/enterrados, cabos junto) sobre as cenas de
# setor atuais e mede o resultado final de uma passada só: pontas de cabo x fixação, cabos colados em poste e pé de cada poste movido.
import io, contextlib, json, numpy as np, collections, re
src = open("censo_depois.py", encoding="utf-8").read()
cab, cauda = src.split("# ---------- censo DEPOIS")
cauda = cauda.split(chr(10), 1)[1]
SETE = {"Poste_rua_002", "Poste_rua_003", "Poste_rua_004", "Poste_rua_005", "Poste_rua_007", "Poste_rua_010", "Poste_056"}
cab = cab.replace('postes = {k: v for k, v in postes.items() if _ativo.get(k, True)}', 'postes = {k: v for k, v in postes.items() if _ativo.get(k, True) or v["nome"] in SETE}')
ns = {"SETE": SETE}
with contextlib.redirect_stdout(io.StringIO()): exec(cab, ns)
postes, cabos, mover, montar, medir, s_de, pontas, fixacao = ns["postes"], ns["cabos"], ns["mover"], ns["montar"], ns["medir_pontas"], ns["s_de"], ns["pontas"], ns["fixacao"]
antes = ns["antes_real"]
# ---- H: 7 postes de luz
H = json.load(open("luz7.json")); movidos = {}
for r in H:
    k = [k for k, v in postes.items() if v["nome"] == r["poste"] and np.linalg.norm(v["o"] - r["de"]) < 0.1]
    if not k: print("H não achado", r["poste"]); continue
    d = np.array(r["para"]) - np.array(r["de"]); mover(postes[k[0]], d); movidos[k[0]] = ("H", r["para"])
# ---- I: postes + cabos
P4 = json.load(open("plano4.json")); ctrl = collections.defaultdict(dict)
for m in P4["movimentos"]:
    k = m["poste"] + "@" + m["cena"]
    if k not in postes: print("I não achado", k); continue
    mover(postes[k], np.array(m["d"])); movidos[k] = ("I", (np.array(m["pe"]) + m["d"]).tolist())
for d in P4["deformacoes"]:
    ci = [i for i, c in enumerate(cabos) if c["nome"] == d["cabo"] and c["cena"] == d["cena"] and np.linalg.norm(c["a"] - d["a"]) < 0.05]
    if not ci: print("cabo não achado", d["cabo"]); continue
    for s, v in d["ctrl"]: ctrl[ci[0]][s] = np.array(v)
montar()
def deformar(c, cc):
    xs = sorted(cc); vs = [cc[s] for s in xs]
    if xs[0] > 0.0: xs = [0.0] + xs; vs = [np.zeros(3)] + vs
    if xs[-1] < 1.0: xs = xs + [1.0]; vs = vs + [np.zeros(3)]
    s = np.clip(s_de(c, c["W"]), 0, 1); return c["W"] + np.stack([np.interp(s, xs, [v[i] for v in vs]) for i in range(3)], 1)
for ci, cc in ctrl.items():
    c = cabos[ci]; W2 = deformar(c, cc); a, b, L = pontas(W2); c["W"], c["a"], c["b"] = W2, a, b
depois = medir(cabos)
# colados (mesma régua do censo_depois, agora com os 7 postes ligados)
ns.update(dict(cabos=cabos, antes_real=depois, postes=postes))
with contextlib.redirect_stdout(io.StringIO()): exec(cauda.replace('json.dump(rel, open(sys.argv[1] if len(sys.argv) > 1 else "censo_depois.json", "w"), indent=1, default=str)', 'pass'), ns)
rel = ns["rel"]
# pé de cada poste movido no chão real
from chao3 import chao
pes = []
for k, (passo, alvo) in movidos.items():
    v = postes[k]; Wp = np.vstack([P for _, P, _ in v["partes"]]); y0 = Wp[:, 1].min(); c = Wp[Wp[:, 1] < y0 + 0.05][:, [0, 2]].mean(0)
    yc, nc = chao(c[0], c[1], y0 + 0.6); pes.append((v["nome"], passo, round(float(c[0]), 2), round(float(y0), 3), round(float(c[1]), 2), None if yc is None else round((y0 - yc) * 100, 1), nc))
fora = [p for p in pes if p[5] is None or p[5] > 1 or p[5] < -5]
out = dict(pontas=rel["pontas"], colados=rel["colados"], colados_lista=rel["colados_lista"], postes_movidos=len(pes), pe_fora=fora, pes=pes)
json.dump(out, open("simular_HI.json", "w"), indent=1, default=str)
print(json.dumps(rel["pontas"])); print("colados:", rel["colados"], rel["colados_lista"][:8]); print("postes movidos:", len(pes), "| pé fora (>1 cm no ar ou >5 cm enterrado):", len(fora), fora[:10])
