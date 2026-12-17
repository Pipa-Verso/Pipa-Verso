# P01c: mede as 3 ações aprovadas da remada (prova do defeito no clipe original). Só lê.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
import json
PA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medidas/"; os.makedirs(PA, exist_ok=True)
for nome in ("xl_remar", "xl_remar_entra", "xl_remar_sai"):
    med = medir_acao(nome + "_APROVADA", nome + "_APROVADA_skate")
    json.dump(med, open(PA + f"antes_{nome}.json", "w"), default=str)
    print("=====", nome + "_APROVADA", len(med), "q"); tabela(med); print("TREMOR", tremor(med)[:6])
    a, b = med[0]['pos'], med[-1]['pos']; print("laço: maior diferença primeiro×último (mm)", round(max((Vector(a[o]) - Vector(b[o])).length for o in a) * 1000, 2))
print("CHAO skate_base", CHAO, "G", tuple(G.location))
