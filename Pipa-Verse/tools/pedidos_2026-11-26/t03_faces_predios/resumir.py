# Resume res_mundo.json: por objeto (mesma malha) e por par de objetos (entre objetos).
import json, sys
from collections import defaultdict
r = json.load(open("res_mundo.json", encoding="utf-8")); info = r["info"]
mesma = defaultdict(lambda: [0, 0.0, set()]); entre = defaultdict(lambda: [0, 0.0, set(), set()])
for p in r["pares"]:
    if p["a"] == p["b"]:
        x = mesma[p["a"]]; x[0] += 1; x[1] += p["area"]; x[2].update([(p["sa"], p["ta"]), (p["sb"], p["tb"])])
    else:
        a, b = sorted((p["a"], p["b"])); x = entre[(a, b)]; x[0] += 1; x[1] += p["area"]
        x[2].add(p["ta"] if a == p["a"] else p["tb"]); x[3].add(p["tb"] if a == p["a"] else p["ta"])
lim = float(sys.argv[1]) if len(sys.argv) > 1 else 0.05
print("== MESMA MALHA (faces de cima sobrepostas dentro do mesmo objeto) ==")
for k, (n, a, f) in sorted(mesma.items(), key=lambda x: -x[1][1]):
    if a < lim: continue
    print(f"{n:4d} pares {len(f):4d} faces {a:9.2f} m2  {info[k]['caminho']}  [{info[k]['mesh']}] ({info[k]['arquivo']})")
print("== ENTRE OBJETOS ==")
for (a_, b_), (n, a, fa, fb) in sorted(entre.items(), key=lambda x: -x[1][1]):
    if a < lim: continue
    print(f"{n:4d} pares {len(fa):3d}/{len(fb):3d} faces {a:9.2f} m2  {info[a_]['caminho']} [{info[a_]['mesh']}]  X  {info[b_]['caminho']} [{info[b_]['mesh']}]")
