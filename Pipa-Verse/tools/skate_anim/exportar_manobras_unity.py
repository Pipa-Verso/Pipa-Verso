# 17/10/2026 — Exporta para o Unity as manobras da Reelo Skate (mesmo formato do exportar_xl_unity.py do ollie aprovado):
# corpo → Resources/pose_skate_mn_<id>.json; shape → Resources/skate_mn_<id>.json (+ q_pop, q_pouso, virado, corpo das manobras
# do ar, que o Skate.cs usa para o pop, o voo esticado e o jeito de seguir depois do pouso).
# Uso: ACOES = {"sk_trick_kickflip": "kickflip", "mn_5050": "grind_50_50", ...} → exec
import bpy, json
ACOES_MN = dict(globals().get("ACOES", {}))
ACOES = {a: "mn_" + n for a, n in ACOES_MN.items()}
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/skate_anim/exportar_xl_unity.py", encoding="utf-8").read())
for acao, nome in ACOES.items():
    a = bpy.data.actions.get(acao + "_APROVADA") or bpy.data.actions[acao]
    arq = UN + f"skate_{nome}.json"; d = json.load(open(arq))
    if "q_pouso" in a.keys():
        d["q_pop"] = int(a["q_pop"]); d["q_pouso"] = int(a["q_pouso"]); d["virado"] = int(a.get("virado", 0)); d["corpo"] = int(a.get("corpo", 0))
    json.dump(d, open(arq, "w"), separators=(",", ":"))
    print("manobra", nome, "q_pop", d.get("q_pop"), "q_pouso", d.get("q_pouso"), "virado", d.get("virado"), "corpo", d.get("corpo"))
