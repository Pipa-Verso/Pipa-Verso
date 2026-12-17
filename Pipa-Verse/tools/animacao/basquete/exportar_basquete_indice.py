# Completa o indice_basquete.json com laço e esteira (m/s) tirados das definições do gerador aprovado.
import bpy, json
src = open(r"D:/Pipa Verse/Pipa-Verse/tools/animacao/basquete/basquete_enterradas_APROVADA_fonte.py", encoding="utf-8").read()
src = src[:src.index("# ================================================================ gera, confere")]
g = {"__name__": "diag", "bpy": bpy}; exec(compile(src, "defs", "exec"), g)
p = "C:/re_skate/unity_stage/basquete/indice_basquete.json"; ind = json.load(open(p, encoding="utf-8"))
for k, v in g["MOV"].items():
    a = ind["acoes"].get(k[3:])
    if a is None: print("falta", k); continue
    a["laco"] = bool(v[1]); a["periodo"] = int(v[0])
    a["esteira_frente"] = round(g["ESTEIRA"].get(k, 0.0) * 30, 4); a["esteira_lado"] = round(g["ESTEIRA_LAT"].get(k, 0.0) * 30, 4)
json.dump(ind, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print({k: (v["periodo"], v["esteira_frente"], v["esteira_lado"]) for k, v in ind["acoes"].items() if v["laco"]})
