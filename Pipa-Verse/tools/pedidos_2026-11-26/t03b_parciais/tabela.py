# Tabela por objeto (par de objetos): area sobreposta ANTES (base, pares >= 1 cm2) x DEPOIS (final, pares >= 1 cm2 e >= 1 mm2).
import json, os
from collections import defaultdict
AQUI = os.path.dirname(os.path.abspath(__file__))
o = json.load(open(os.path.join(AQUI, "objetos.json"), encoding="utf-8"))["objetos"]
def soma(arq, lim=0):
    s = defaultdict(float)
    for x in json.load(open(os.path.join(AQUI, arq))):
        if x["area"] < lim: continue
        s[" X ".join(sorted({o[x["a"]]["caminho"].rsplit("/", 1)[1], o[x["b"]]["caminho"].rsplit("/", 1)[1]}))] += x["area"]
    return s
A = soma("pares_base.json"); B1 = soma("pares_final_mm2.json", 1e-4); B2 = soma("pares_final_mm2.json")
fim = json.load(open(os.path.join(AQUI, "pares_final_mm2.json")))
L = [f"TOTAL antes (pares >= 1 cm2): {sum(A.values()):.4f} m2 | depois (pares >= 1 cm2): {sum(B1.values()):.4f} m2 | "
     f"depois (pares >= 1 mm2): {sum(B2.values()):.6f} m2 em {len(fim)} pares, maior par {max(x['area'] for x in fim)*1e4:.3f} cm2", ""]
L.append(f"{'antes m2':>10} {'depois>=1cm2':>12} {'depois>=1mm2':>12}  objeto(s)")
for k, v in sorted(A.items(), key=lambda x: -x[1]):
    L.append(f"{v:10.4f} {B1.get(k, 0):12.4f} {B2.get(k, 0):12.6f}  {k}")
L.append(""); L.append("SO NO FINAL (pares de 1 mm2 a 1 cm2 que nao existiam acima de 1 cm2 na base):")
for k, v in sorted(B2.items(), key=lambda x: -x[1]):
    if k not in A: L.append(f"{'':10} {B1.get(k, 0):12.4f} {v:12.6f}  {k}")
open(os.path.join(AQUI, "tabela_objetos.txt"), "w", encoding="utf-8").write("\n".join(L) + "\n")
print("\n".join(L[:30])); print("linhas:", len(L))
