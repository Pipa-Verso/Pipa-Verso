# P01d: mede COM TÊNIS, em todos os quadros, as ações _APROVADA de skate que vão ao jogo (as 38 que faltavam). SUF="_APROVADA" (antes)
# ou "_v2" (depois; só as que existem). Saída: medidas/<antes|depois>_<ação>.json
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
import json, time
PA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01d_manobras/medidas/"; SUF = globals().get("SUF", "_APROVADA"); t0 = time.time()
base = sorted(a.name[:-9] for a in bpy.data.actions if a.name.endswith("_APROVADA") and (a.name + "_skate") in bpy.data.actions and not a.name.startswith(("xl_remar", "xl_andar")))
SO = globals().get("SO")
for b in base:
    if SO and b not in SO: continue
    nome = b + SUF
    if nome not in bpy.data.actions or (nome + "_skate") not in bpy.data.actions: continue
    med = medir_acao(nome, nome + "_skate"); json.dump(med, open(PA + ("antes_" if SUF == "_APROVADA" else "depois_") + b + ".json", "w"), default=str)
    print(nome, len(med), "q", round(time.time() - t0), "s")
print("fim", len(base))
