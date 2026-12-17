# T4 (18/11/2026): save de TESTE = cópia do save do Eduardo + skins apagadas (como um save antigo). Nunca grava no save dele:
# só escreve save_teste.json aqui; quem coloca no lugar (e devolve o original) é o passo do teste.
import json, sys
d = json.load(open("jogador_eduardo_original.json", encoding="utf-8-sig"))
d["reeloCoins"] = 450                                  # o saldo do vídeo do Eduardo
d["equip"]["skins"] = ["pipa_ceu", "pipa_plastico_azul", "pipa_modelo_losango_chevron", "pipa_modelo_raia_cruz_azul", "pipa_tecido_bicolor"]
for i in d["equip"]["itens"]:
    if i["tipo"] == "pipa": i["skin"] = "pipa_tecido_bicolor"; i["material"] = 2   # Tecido equipada
d["itens"].append("pipa_fogo")                         # save bem antigo: skin na lista de itens
d["pipaModelo"] = "pipa_fogo"
json.dump(d, open("save_teste.json", "w", encoding="utf-8"), ensure_ascii=False, indent=4)
print("coins", d["reeloCoins"], "skins", d["equip"]["skins"], "intro", d["introConcluida"])
