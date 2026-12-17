exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada17_blender/lib.py", encoding="utf-8").read())
import json
sc.render.fps = 30
SUF = SUFIXO if 'SUFIXO' in globals() else '_ANTES'
out = {}
for n in ['cadeira_sentar','cadeira_sentado','cadeira_levantar','pegar_chao','reacao_cambalear','reacao_cair','reacao_levantar']:
    if (n + SUF) in bpy.data.actions: out[n] = medir_acao(n + SUF)
json.dump(out, open(r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada17_blender/med" + SUF + ".json", "w"), indent=0)
result = {n: {k: v for k, v in r.items() if k not in ('serie',)} for n, r in out.items()}
