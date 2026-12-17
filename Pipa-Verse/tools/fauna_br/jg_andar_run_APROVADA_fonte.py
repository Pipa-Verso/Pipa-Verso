import math
F = r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_andar.py"
P0 = dict(globals().get("PRM_A", {}))
ns = dict(P0); ns["REP"] = 1; ns["DROP_"] = None
for it in range(3):
    exec(open(F, encoding="utf-8").read(), ns); T = ns["T"]; N = ns["NEED"]
    M = [max(N[(i + k) % T] for k in range(-2, 3)) for i in range(T)]; w = [math.exp(-(k / 1.6) ** 2) for k in range(-6, 7)]
    D = [max(m, sum(M[(i + k) % T] * w[k + 6] for k in range(-6, 7)) / sum(w)) for i, m in enumerate(M)]
    ns = dict(P0); ns["REP"] = 1; ns["DROP_"] = D
ns["REP"] = P0.get("REP", 4); exec(open(F, encoding="utf-8").read(), ns)
print("DROP (mm):", [round(x * 1000) for x in D])
