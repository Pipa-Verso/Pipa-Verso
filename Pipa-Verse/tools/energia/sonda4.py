import sys, json
D = r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova"
if D not in sys.path: sys.path.insert(0, D)
import ln_ruas
L = ln_ruas.todas_linhas()
out = {}
for nome, (pts, larg, calc, pontas) in L.items():
    out[nome] = {"pts": [list(p) for p in pts], "larg": larg, "calc": calc}
    print(nome, len(pts), "larg", larg, "calc", calc, "pts0", [round(v, 1) for v in pts[0]], "fim", [round(v, 1) for v in pts[-1]])
json.dump(out, open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\ln_ruas.json", "w"))
