# P01c emendas, passo 1: ponto de apoio do andar, poses de partida misturadas (entrada, saída) e trilhas do shape ancoradas no pé de apoio.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/emendas_lib.py", encoding="utf-8").read())
import json
# o shape do andar fica onde está no quadro 0; o ponto de apoio dos dois tornozelos é o do andar
_usar(G, bpy.data.actions["xl_andar_v2"]); _usar(SK, bpy.data.actions["xl_andar_APROVADA_skate"]); sc.frame_set(0); _upd()
A_L = tuple(_rel('LeftFoot')); A_R = tuple(_rel('RightFoot'))
print("ponto de apoio (m, em relação ao shape): tornozelo E", [round(c, 4) for c in A_L], "tornozelo D", [round(c, 4) for c in A_R])
json.dump({"A_L": A_L, "A_R": A_R}, open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/apoio.json", "w"))
INI = {0: 1.0, 1: 0.93, 2: 0.75, 3: 0.5, 4: 0.25, 5: 0.08}                      # andar é quase parado: a entrada começa devagar
FIM_E = {8: 0.05, 9: 0.2, 10: 0.42, 11: 0.68, 12: 0.9, 13: 1.0, 14: 1.0}            # a entrada chega aos poucos na 1ª pose do laço
INI_S = {0: (1.0, 25), 1: (0.9, 26), 2: (0.72, 27), 3: (0.5, 28), 4: (0.28, 29), 5: (0.1, 30)}     # a saída continua o movimento do laço e sai dele aos poucos
PERNA_D = ('RightUpLeg', 'RightLeg', 'RightFoot', 'RightToeBase')                   # ... menos a perna direita (no laço o pé segue para a frente; na saída ele fica)
FASE_D = globals().get('FASE_D', {1: 25.58, 2: 26.02, 3: 26.1, 4: 26.08, 5: 26.0})      # 24/11: a perna direita continua o laço FREANDO (antes parava seca no q25: tranco na emenda laço→saída)
fonte("xl_remar_entra_APROVADA", "P01c_fonte_entra", [("xl_andar_APROVADA", 0, INI), ("xl_remar_APROVADA", 0, FIM_E)])
fonte("xl_remar_sai_APROVADA", "P01c_fonte_sai", [("xl_remar_APROVADA", 25, INI_S, PERNA_D, FASE_D), ("xl_andar_APROVADA", 0, {15: 0.05, 16: 0.2, 17: 0.45, 18: 0.75, 19: 1.0, 20: 1.0})])
E = lambda f: ('LeftFoot', A_L)
trilha("xl_remar_APROVADA", "xl_remar_APROVADA_skate", "P01c_trilha_remar", E)
trilha("xl_andar_APROVADA", "xl_andar_APROVADA_skate", "P01c_trilha_andar", E)
trilha("P01c_fonte_entra", "xl_remar_entra_APROVADA_skate", "P01c_trilha_entra", E)
trilha("P01c_fonte_sai", "xl_remar_sai_APROVADA_skate", "P01c_trilha_sai", lambda f: ('LeftFoot', A_L) if f <= 1 else (('RightFoot', A_R) if f >= 10 else None))
print("fontes e trilhas prontas:", sorted(a.name for a in bpy.data.actions if a.name.startswith("P01c_")))
