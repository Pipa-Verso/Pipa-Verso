SO_AJUSTE = False
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\deitar_onca.py", encoding="utf-8").read()
exec(src.split("CAB_DEIT = (12, -18, 0)")[0])
CAB_DEIT = (12, -18, 0)
grp = lambda pre: [v.index for v in g.data.vertices if dom(v).startswith(pre)]
G = {"pelve": grp(("pelve",)), "lombar": grp(("lombar",)), "coxa": grp(("coxa",)), "perna": grp(("perna",)), "canela": grp(("canela", "dedost")), "rabo": grp(("rabo",)), "torax": grp(("torax", "axila")), "ante": grp(("antebraco", "mao", "dedosf"))}
PRM.update(SD=0.258, EH=0.078, RB=0.0, JZ=0.0)
for hd in (0.26, 0.29, 0.32, 0.35, 0.38):
    PRM["HD"] = hd; pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1)
    print("HD", hd, " ".join(f"{k} {malha_min(v)*1000:.0f}" for k, v in G.items()))
