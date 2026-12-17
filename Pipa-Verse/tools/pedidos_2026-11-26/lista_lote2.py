# Lista os arquivos de Assets que os aplicadores T01 (skate grama), T03b (parciais) e T06b (chão azul) gravaram,
# lendo os logs/manifestos deles (sem varrer a pasta Assets inteira).
import json, os, re
R = "D:/Pipa Verse/Pipa-Verse/"
P = R + "tools/pedidos_2026-11-26/"
saida = set()
def norm(p):
    p = p.replace(chr(92), "/")
    i = p.find("Assets/")
    return "PipaVerse-Unity63/" + p[i:] if i >= 0 else None
for log in ["t01_skate_grama/aplicado.log", "t03b_parciais/aplicado.log", "t06b_chao_azul/aplicado.log"]:
    for linha in open(P + log, encoding="utf-8", errors="ignore"):
        for m in re.findall(r"[A-Za-z]:[^\s|]*Assets[^\s|]*", linha):
            n = norm(m)
            if n: saida.add(n)
m = json.load(open(P + "t03b_parciais/md5.json", encoding="utf-8"))
itens = m.items() if isinstance(m, dict) else []
for k, v in itens:
    n = norm(k)
    if n: saida.add(n)
for nome in ["t06b_chao_azul/esperado.json"]:
    try:
        e = json.load(open(P + nome, encoding="utf-8"))
        for k in (e.keys() if isinstance(e, dict) else []):
            n = norm(k)
            if n: saida.add(n)
    except Exception as ex:
        print("aviso", nome, ex)
saida.add("PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity")
ok = sorted(p for p in saida if os.path.exists(R + p))
open(P + "lote2_arquivos.txt", "w", encoding="utf-8", newline="\n").write("\n".join(ok) + "\n")
print("achados", len(saida), "existentes", len(ok))
for p in ok[:8]: print(" ", p)
