src = open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\deitar_onca.py", encoding="utf-8").read()
exec(src.split("CAB_DEIT = (12, -18, 0)")[0])
CAB_DEIT = (12, -18, 0)
grp = lambda pre: [v.index for v in g.data.vertices if dom(v).startswith(pre)]
G = {"pelve": grp(("pelve",)), "lombar": grp(("lombar",)), "coxa": grp(("coxa",)), "perna": grp(("perna",)), "canela": grp(("canela", "dedost")), "rabo": grp(("rabo",)), "torax": grp(("torax", "axila")), "ante": grp(("antebraco", "mao", "dedosf"))}
for C in globals()["CS"]:
    PRM.update(dict(zip(("SD", "HD", "EH", "JZ", "RB"), C))); pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1)
    print(C, " ".join(f"{k} {malha_min(v)*1000:.0f}" for k, v in G.items()))
