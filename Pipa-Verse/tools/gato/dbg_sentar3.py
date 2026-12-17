exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\sentar_pose.py", encoding="utf-8").read().split("# busca:")[0])
ANGP, K, HY, HZ = g["sentar"]; INCL_CANELA[0] = g.get("incl_canela", 0.87)
arm.animation_data.action = None
corpo(ANGP, K, HY, HZ); info = pernas(1.0); P = arm.pose.bones
for l in "ED":
    print(l, "quadril", tuple(round(x,3) for x in P[f"coxa.{l}"].head), "joelho", tuple(round(x,3) for x in P[f"perna.{l}"].head), "jarrete", tuple(round(x,3) for x in P[f"canela.{l}"].head), "fim canela", tuple(round(x,3) for x in P[f"canela.{l}"].tail), "dedos", tuple(round(x,3) for x in P[f"dedost.{l}"].head), "dist quad-jar", round(info["T" + l], 4))
print("comprimentos coxa/perna/canela", round(COMP["coxa.E"],4), round(COMP["perna.E"],4), round(COMP["canela.E"],4), "incl", INCL_CANELA[0])
