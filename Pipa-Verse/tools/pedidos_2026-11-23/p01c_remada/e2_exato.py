# P01c emendas, passo 2: o quadro da emenda recebe EXATAMENTE a pose do clipe vizinho (v2) e as trilhas do shape são refeitas sobre as
# ações finais (o tornozelo de apoio fica no mesmo ponto do shape nos quatro clipes).
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/emendas_lib.py", encoding="utf-8").read())
import json
ap = json.load(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/apoio.json")); A_L = tuple(ap["A_L"]); A_R = tuple(ap["A_R"])
V = {1: 0.6, 2: 0.3, 3: 0.1}
emenda_exata("xl_remar_entra_v2", 0, "xl_andar_v2", 0, V)
emenda_exata("xl_remar_entra_v2", 14, "xl_remar_v2", 0, {13: 1.0, 12: 0.75, 11: 0.45, 10: 0.2, 9: 0.05})
emenda_exata("xl_remar_sai_v2", 0, "xl_remar_v2", 25, globals().get("V_SAI", {1: 0.93, 2: 0.75, 3: 0.5, 4: 0.27, 5: 0.1}))      # 24/11: diluição mais lenta (a rápida puxava o pé direito para fora de uma vez: tranco)
emenda_exata("xl_remar_sai_v2", 20, "xl_andar_v2", 0, {19: 1.0, 18: 0.75, 17: 0.45, 16: 0.2, 15: 0.05})
E = lambda f: ('LeftFoot', A_L)
for corpo, sk_orig, regra in (("xl_andar_v2", "xl_andar_APROVADA_skate", E), ("xl_remar_v2", "xl_remar_APROVADA_skate", E), ("xl_remar_entra_v2", "xl_remar_entra_APROVADA_skate", E),
                              ("xl_remar_sai_v2", "xl_remar_sai_APROVADA_skate", lambda f: ('LeftFoot', A_L) if f <= 1 else (('RightFoot', A_R) if f >= 10 else None))):
    trilha(corpo, sk_orig, "P01c_tmp", regra)
    velha = bpy.data.actions.get(corpo + "_skate")
    if velha: bpy.data.actions.remove(velha)
    bpy.data.actions["P01c_tmp"].name = corpo + "_skate"
_usar(G, bpy.data.actions["xl_remar_v2"]); _usar(SK, bpy.data.actions["xl_remar_v2_skate"]); sc.frame_set(0); _upd()
print("emendas exatas e trilhas finais prontas")
