exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada17_blender/lib.py", encoding="utf-8").read())
import json
sc.render.fps = 30
out = {}
for n in ['cadeira_sentar','cadeira_sentado','cadeira_levantar','pegar_chao_genies','reacao_cambalear_APROVADA','reacao_cair_APROVADA','reacao_levantar_APROVADA']:
    out[n] = medir_acao(n)
json.dump(out, open(r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada17_blender/med_antes.json", "w"), indent=0)
result = {n: {k: v for k, v in r.items() if k != 'serie'} for n, r in out.items()}
