exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_deitar.py", encoding="utf-8").read())
for hd in globals().get("HDS", (0.40, 0.44, 0.48)):
    for jx in (0.04,):
        PRM.update(SD=0.40, HD=hd, EH=0.075, JZ=0.06, RB=0.0, JX=jx)
        for it in range(14):
            pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1)
            PRM["EH"] += (0.002 - malha_min(ANTE)) * 0.8; PRM["JZ"] = max(0.02, min(0.2, PRM["JZ"] + (0.002 - malha_min(CANELA)) * 0.8))
            PRM["SD"] += (malha_min(FRENTE) - 0.003) * 0.6; PRM["RB"] += (0.003 - malha_min(RABO)) * 150
        pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1)
        print("HD %.2f JX %.2f | SD %.3f JZ %.3f | mín (mm) frente %.0f trás %.0f ante %.0f canela %.0f rabo %.0f geral %.0f" % ((hd, jx, PRM["SD"], PRM["JZ"]) + tuple(malha_min(x) * 1000 for x in (FRENTE, TRAS, ANTE, CANELA, RABO, TUDO))))
