exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\sentar_pose.py", encoding="utf-8").read().split("# busca:")[0])
for s in (0.0, 1.0):
    info = pose(s, 0.0, -0.125); P = arm.pose.bones
    print("s", s, "pelve cabeça", tuple(round(x,3) for x in P["pelve"].head), "lombar", tuple(round(x,3) for x in P["lombar"].head), "torax", tuple(round(x,3) for x in P["torax"].head), "ombroE", tuple(round(x,3) for x in P["escapula.E"].tail), "cabeca", tuple(round(x,3) for x in P["cabeca"].head))
