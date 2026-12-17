# I07c — relatório combinado (estado depois do i07b + i07c) no formato do novos/relatorio.json, para os conferidores
import json, os
AQUI = os.path.dirname(os.path.abspath(__file__))
b = json.load(open(os.path.join(AQUI, "novos", "relatorio.json"), encoding="utf-8"))
c = json.load(open(os.path.join(AQUI, "novos_c", "relatorio_c.json"), encoding="utf-8"))
arq = dict(b["arquivos"])
for rp, e in c["arquivos"].items(): arq[rp] = {"novo": os.path.join("..", "novos_c", e["novo"]), "md5_partida": e["md5_partida_original"], "md5_novo": e["md5_novo"]}
r = dict(b); r["arquivos"] = arq
json.dump(r, open(os.path.join(AQUI, "novos", "relatorio_bc.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
print(len(arq), "arquivos no estado b+c")
