# T12 (26/11/2026): aplica a regra nova (t12_regra.py) à rede de HOJE (tools/energia/cidade/rede_nova.json = a mesma do RE_Fiacao.glb
# e do RE_Ramais.glb: 1.055 de 1.057 nomes casam) e lista o que SAI. Bases dos postes: quadros_postes.json (x, y, z de cada poste).
# Travessia que a regra só aceita como "única ligação" fica apenas se, sem ela, a rede se parte. Saída: t12_plano.json.
import json, math, collections, sys
from t12_regra import motivo_vao, motivo_ramal, classe_travessia, eixos_cruzados, terreno
C = r"D:/Pipa Verse/Pipa-Verse/tools/energia/cidade/"
R = json.load(open(C + "rede_nova.json", encoding="utf-8")); Q = json.load(open(C + "quadros_postes.json"))
B = [tuple(q["p"]) for q in Q]; P = R["postes"]
def comp(vaos):
    pai = list(range(len(B)))
    def f(x):
        while pai[x] != x: pai[x] = pai[pai[x]]; x = pai[x]
        return x
    for a, b in vaos: pai[f(a)] = f(b)
    return [f(i) for i in range(len(B))]
cands = []
for a, b, tipo, *al in R["vaos"]:
    mesma = P[a]["linha"] == P[b]["linha"] and P[a]["linha"] >= 0
    m = motivo_vao(B[a], B[b], "linha" if mesma else "esquina", P[a]["linha"] if mesma else None)
    if m is None: continue
    ilha_ok = motivo_vao(B[a], B[b], "ilha", P[a]["linha"] if mesma else None) is None
    cands.append({"nome": f"Fios_RE_{a:04d}_{b:04d}", "a": a, "b": b, "tipo": tipo, "motivo": m, "ilha_ok": ilha_ok,
                  "L": round(math.dist(B[a][:2], B[b][:2]), 1)})
fora = {(c["a"], c["b"]) for c in cands}
base = [(a, b) for a, b, *_ in R["vaos"] if (a, b) not in fora]
fica = []
for c in sorted([c for c in cands if c["ilha_ok"]], key=lambda c: c["L"]):
    k = comp(base)
    if k[c["a"]] != k[c["b"]]: base.append((c["a"], c["b"])); fica.append(c)
ficaset = {c["nome"] for c in fica}
sai_v = [c for c in cands if c["nome"] not in ficaset]
mot = collections.Counter(v["motivo"].split("(")[0].strip() for v in sai_v)
sai_r = []
for i, r in enumerate(R["ramais"]):
    a = B[r["de"]]; x, y = r["ate"]; tz = terreno(x, y)
    zc = a[2] if (tz < -1e8 or abs(tz - a[2]) < 3) else tz          # chão da casa: terreno onde ele difere > 3 m da base do poste
    m = motivo_ramal(a, (x, y, zc), travessia_ok=True)   # travessia reta até a casa da frente fica (prática da rede BT)
    if m: sai_r.append({"nome": f"Ramal_RE_{i:04d}", "de": r["de"], "ate": r["ate"], "motivo": m}); mot[m.split("(")[0].strip()] += 1
c0 = len(set(comp([(a, b) for a, b, *_ in R["vaos"]]))); c1 = len(set(comp(base)))
json.dump({"vaos_saem": sai_v, "ramais_saem": sai_r, "travessias_que_ficam": fica, "componentes_antes": c0, "componentes_depois": c1},
          open("t12_plano.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("vãos hoje", len(R["vaos"]), "saem", len(sai_v), "| ramais hoje", len(R["ramais"]), "saem", len(sai_r))
print("travessias em ângulo reto que ficam (única ligação daquela parte):", len(fica))
print("motivos:", mot.most_common())
print("partes da rede: antes", c0, "depois", c1)
