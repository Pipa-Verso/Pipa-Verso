# I08b: Laje Nova (rede antiga Fios_LN_aaa_bbb, ReeloCityBairros/Bairro_LajeNova): postes PosteEnergia_LN_* sem nenhum vão na cena
# (pelo nome dos Fios_LN que estão na cena) e sem ponta de ramal a 2,5 m. Procura vão novo até 40 m com a MESMA regra do T12
# (t12_regra.motivo_vao, passo "esquina" = nunca pisa no asfalto, já que a LN não tem eixo próprio na planta) + não passa por prédio
# (predios.py) + não passa a < 0,6 m de outro poste + não é par que o T12b apagou. Base do poste = posição do Transform (a malha do
# poste tem a base em y local 0). Saída: i08b_ln.json + candidatos_ln.txt.
import sys, json, math, re, pickle, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t02_t12_fios")
from t12_regra import motivo_vao
from predios import predio_no_vao
from shapely.geometry import LineString, Point
from base import *
postes, vaos = {}, set()
for ti, (g, fa, M) in trs.items():
    c = caminho(ti)
    m = re.search(r"Bairro_LajeNova/PosteEnergia_LN_(\d+)$", c)
    if m and ativo(ti): W = mundo(ti); postes[int(m.group(1))] = (W[0, 3], W[2, 3], W[1, 3])
    m = re.search(r"Bairro_LajeNova/Fios_LN_(\d+)_(\d+)$", c)
    if m and ativo(ti): vaos.add(tuple(sorted((int(m.group(1)), int(m.group(2))))))
t12b = open(r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t12b_fios_mapa/t12b_plano_unity.txt", encoding="utf-8").read()
apag = {tuple(sorted((int(a), int(b)))) for a, b in re.findall(r"^O\|Fios_LN_(\d+)_(\d+)\|", t12b, re.M)}
pt = pickle.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t12b_fios_mapa/pontas.pkl", "rb"))
fora_b = set(re.findall(r"^O\|(\S+?)\|", t12b, re.M))
ram = [e[:2] for k, v in pt.items() if k.startswith("Ramal_LN") and k not in fora_b for e in (v["A"], v["B"])]
def grau(i): return sum(1 for a, b in vaos if i in (a, b)) + sum(1 for e in ram if math.dist(e, postes[i][:2]) < 2.5)
sem0 = sorted(i for i in postes if grau(i) == 0)
def mot(i, j):
    s_ = LineString([postes[i][:2], postes[j][:2]])
    for k in postes:
        if k not in (i, j) and s_.distance(Point(postes[k][:2])) < 0.6: return f"passa no poste LN_{k:03d}"
    if tuple(sorted((i, j))) in apag: return "par apagado pelo T12b"
    return motivo_vao(postes[i], postes[j], "esquina") or predio_no_vao(postes[i], postes[j])
pai = {i: i for i in postes}
def f(x):
    while pai[x] != x: pai[x] = pai[pai[x]]; x = pai[x]
    return x
for a, b in vaos:
    if a in pai and b in pai: pai[f(a)] = f(b)
sem = set(sem0); novos = []
def legais(i): return [(d, j) for d, j in sorted((math.dist(postes[i][:2], postes[j][:2]), j) for j in postes if j != i) if d <= 40 and mot(i, j) is None]
def liga(i, j, d):
    a, b = sorted((i, j)); apag.add((a, b)); pai[f(a)] = f(b); novos.append({"nome": f"Fios_LN_{a:03d}_{b:03d}", "a": a, "b": b, "L": round(d, 1)})
for i in sem0:
    if i not in sem: continue
    ok = legais(i)
    if ok: d, j = ok[0]; liga(i, j, d); sem.discard(i); sem.discard(j)
def na_rede(i): return any(f(i) == f(k) for k in postes if k not in sem0)
for i in sem0:
    if i in sem or na_rede(i): continue
    comp = [k for k in sem0 if f(k) == f(i)]
    cand = sorted((d, k, j) for k in comp for d, j in legais(k) if f(j) != f(k))
    if cand: d, k, j = cand[0]; liga(k, j, d)
for v in novos: v["rede"] = na_rede(v["a"])
bloq = []
for i in sorted(sem):
    viz = sorted((math.dist(postes[i][:2], postes[j][:2]), j) for j in postes if j != i)[:4]
    bloq.append({"poste": f"PosteEnergia_LN_{i:03d}", "xy": [round(postes[i][0]), round(postes[i][1])], "vizinhos": [(f"LN_{j:03d}", round(d, 1), mot(i, j) or "ok") for d, j in viz]})
json.dump({"postes_sem_fio_antes": [f"PosteEnergia_LN_{i:03d}" for i in sem0], "novos": novos, "bloqueados": bloq}, open("i08b_ln.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
with open("candidatos_ln.txt", "w", encoding="utf-8") as fo:
    fo.write(f"Laje Nova: {len(postes)} postes, {len(vaos)} Fios_LN na cena; sem fio ANTES: {len(sem0)} {[f'LN_{i:03d}' for i in sem0]}\n")
    fo.write(f"vãos LN novos pela regra: {len(novos)}\n")
    for v in novos: fo.write(f"  {v['nome']}  L {v['L']} m  {'ligado à rede' if v['rede'] else 'parte isolada'}\n")
    fo.write(f"postes LN BLOQUEADOS: {len(bloq)}\n")
    for b_ in bloq: fo.write(f"  {b_['poste']} {b_['xy']}: " + "; ".join(f"{j} {d} m: {m}" for j, d, m in b_["vizinhos"]) + "\n")
print(open("candidatos_ln.txt", encoding="utf-8").read())
