import sys, json, importlib
D = r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova"
sys.path.insert(0, D)
import ln_planta, ln_ruas; importlib.reload(ln_planta); importlib.reload(ln_ruas)
ls = ln_ruas.todas_linhas()
json.dump({k: {"pts": [list(map(float, p)) for p in v[0]], "larg": v[1], "calc": v[2], "pontas": list(v[3])} for k, v in ls.items()},
          open(D + r"\linhas.json", "w"))
print("linhas", {k: len(v[0]) for k, v in ls.items()})
