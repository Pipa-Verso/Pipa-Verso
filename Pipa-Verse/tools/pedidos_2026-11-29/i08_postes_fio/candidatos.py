# I08b: postes RE que ficaram SEM NENHUM fio depois do I08 (os 24 que o T12/T12b deixou sem vão): procura vão NOVO pela regra
# aprovada do T12 (t12_regra.motivo_vao: sem asfalto por dentro/diagonal, mesmo nível ou rampa ≤ 12 %, telecom ≥ 4,5 m) até 40 m.
# Guloso: cada poste sem fio liga primeiro num vizinho COM rede (mais perto), senão no vizinho sem fio mais perto; repete até
# não mudar. Também recusa vão que passa por prédio (predios.py). Vãos que o T12/T12b apagaram nunca voltam (mesmo par). Saída: i08b_novos.json + candidatos.txt.
import sys, json, math, re
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t02_t12_fios")
from t12_regra import motivo_vao
import censo
from censo import P, R
Q = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/energia/cidade/quadros_postes.json")); B = [tuple(q["p"]) for q in Q]
EIX = censo.EIX
alvo = json.load(open("i08_alvo.json"))["vaos"]
apagados = {tuple(sorted((int(a), int(b)))) for a, b in re.findall(r"Fios_RE_(\d{4})_(\d{4})", " ".join(censo.fora_v))}
sem = set(censo.censo(set(alvo)))
from predios import predio_no_vao
from shapely.geometry import LineString as _LS, Point as _Pt
def passa_poste(i, j):
    s_ = _LS([B[i][:2], B[j][:2]])
    for k in range(len(P)):
        if k not in (i, j) and s_.distance(_Pt(B[k][:2])) < 0.6: return f"passa no poste {k:04d}"
    return None
def mot(i, j):
    if passa_poste(i, j): return passa_poste(i, j)
    mesma = P[i]["linha"] == P[j]["linha"]
    return motivo_vao(B[i], B[j], "linha" if mesma else "esquina", P[i]["linha"] if mesma else None) or predio_no_vao(B[i], B[j])
# rede de hoje + I08: componentes (union-find) pelos vãos com malha que ficam na cena
pai = list(range(len(P)))
def f(x):
    while pai[x] != x: pai[x] = pai[pai[x]]; x = pai[x]
    return x
for a_, b_ in censo.VAOS_GLB:
    n_ = censo.nome(a_, b_)
    if n_ not in censo.fora_v and (n_ in censo.com_malha or n_ in alvo): pai[f(a_)] = f(b_)
orig = set(sem)
def na_rede(i): return any(f(i) == f(k) for k in range(len(P)) if k not in orig)
def legais(i):
    viz = sorted((math.dist(B[i][:2], B[j][:2]), j) for j in range(len(P)) if j != i and math.dist(B[i][:2], B[j][:2]) <= 40)
    return [(d, j) for d, j in viz if tuple(sorted((i, j))) not in apagados and mot(i, j) is None]
novos = []
def liga(i, j, d):
    a, b = sorted((i, j)); apagados.add((a, b)); pai[f(a)] = f(b); novos.append({"nome": f"Fios_RE_{a:04d}_{b:04d}", "a": a, "b": b, "L": round(d, 1)})
# 1) cada poste sem fio liga no vizinho legal MAIS PERTO (o vão nunca passa por cima de outro poste da mesma linha)
for i in sorted(orig):
    if i not in sem: continue
    ok = legais(i)
    if not ok: continue
    d, j = ok[0]; liga(i, j, d); sem.discard(i); sem.discard(j)
# 2) parte que ficou só entre postes sem fio: liga na rede pelo vão legal mais curto que saia dela, se houver
for i in sorted(orig):
    if i in sem or na_rede(i): continue
    comp = [k for k in orig if f(k) == f(i)]
    cand = sorted((d, k, j) for k in comp for d, j in legais(k) if f(j) != f(k))
    if cand: d, k, j = cand[0]; liga(k, j, d)
for v in novos: v["rede"] = na_rede(v["a"])
bloq = []
for i in sorted(sem):
    viz = sorted((math.dist(B[i][:2], B[j][:2]), j) for j in range(len(P)) if j != i and math.dist(B[i][:2], B[j][:2]) <= 40)
    ms = [(j, round(d, 1), mot(i, j) or "(par apagado pelo T12/T12b)") for d, j in viz[:4]]
    bloq.append({"poste": i, "eixo": EIX[P[i]["linha"]]["nome"], "xy": [round(B[i][0]), round(B[i][1])], "vizinhos": ms})
json.dump({"novos": novos, "bloqueados": bloq}, open("i08b_novos.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
with open("candidatos.txt", "w", encoding="utf-8") as f:
    f.write(f"vãos RE novos pela regra do T12: {len(novos)}\n")
    for v in novos: f.write(f"  {v['nome']}  L {v['L']} m  {'ligado à rede' if v['rede'] else 'parte isolada: só entre postes que estavam sem fio (nenhum vão legal até a rede)'}\n")
    f.write(f"\npostes RE BLOQUEADOS (nenhum vão possível pela regra a ≤ 40 m): {len(bloq)}\n")
    for b_ in bloq: f.write(f"  {b_['poste']:04d} {b_['eixo']} {b_['xy']}: " + "; ".join(f"{j:04d} {d} m: {m}" for j, d, m in b_["vizinhos"]) + "\n")
print(open("candidatos.txt", encoding="utf-8").read())
