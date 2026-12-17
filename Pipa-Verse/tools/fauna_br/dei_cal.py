src = open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\deitar_onca.py", encoding="utf-8").read()
exec(src.split("CAB_DEIT = (12, -18, 0)")[0])
CAB_DEIT = (12, -18, 0)
grp = lambda pre: [v.index for v in g.data.vertices if dom(v).startswith(pre)]
G = {"pelve": grp(("pelve",)), "lombar": grp(("lombar",)), "coxa": grp(("coxa",)), "perna": grp(("perna",)), "canela": grp(("canela", "dedost")), "rabo": grp(("rabo",)), "torax": grp(("torax", "axila")), "ante": grp(("antebraco", "mao", "dedosf"))}
PRM.update(SD=globals().get("SD_", 0.33), HD=globals().get("HD_", 0.38), EH=0.078, RB=0.0, JZ=0.0)
for it in range(20):
    pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1)
    PRM["EH"] += (0.002 - malha_min(G["ante"])) * 0.8; PRM["JZ"] += (0.002 - malha_min(G["canela"])) * 0.8; PRM["RB"] += (0.003 - malha_min(G["rabo"])) * 60
    lb = malha_min(G["lombar"]); PRM["HD"] += (lb - 0.003) * 0.5
pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1)
print({k: round(v, 4) for k, v in PRM.items()}); print(" ".join(f"{k} {malha_min(v)*1000:.0f}" for k, v in G.items()))
