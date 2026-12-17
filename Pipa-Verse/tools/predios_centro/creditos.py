# [19/10/2026] Acrescenta ao CREDITOS.txt da pasta dos prédios os 56 baixados (baixados.json) e tira os Edificio 4/5 (apagados).
import json, os, sys
D = os.path.dirname(os.path.abspath(__file__)); C = os.path.join(sys.argv[1], "CREDITOS.txt")
linhas = [l for l in open(C, encoding="utf8").read().splitlines() if '"Edificio 5"' not in l and '"Edificio 4"' not in l]
d = json.load(open(os.path.join(D, "baixados.json"), encoding="utf8"))
linhas += ["", "Prédios do Centro com cara de Brasil (19/10/2026, seleção SELECAO_BR) - Sketchfab (CC-BY exige crédito no jogo):"]
linhas += [f'- {x["arquivo"]} | "{x["nome"]}" por {x["autor"]} | {x["lic"]} | sketchfab.com/3d-models/{x["uid"]}' for x in d]
open(C, "w", encoding="utf8").write("\n".join(linhas) + "\n")
print(len(d), "créditos")
