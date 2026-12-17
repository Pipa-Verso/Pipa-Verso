import sys, math, json
exec(open("plano11.py",encoding="utf-8").read().replace('out = open(','out = None and open(').split("# ---------------- saída")[0])
REDE2=dict(REDE); REDE2.update(TP)
for c in SEM:
    a=TP[c]; print("==", c.split("/")[-1], [round(v,1) for v in a])
    near=sorted(REDE2.items(), key=lambda kv: math.dist(kv[1][:2],a[:2]))[1:7]
    for n,b in near:
        print("   ", n.split("/")[-1], round(math.dist(a[:2],b[:2]),1), vao(a,b,"ilha"))
