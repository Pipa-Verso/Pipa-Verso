# 2 passadas: mede a queda necessária por quadro (pernas no apoio alcançarem o chão), suaviza e gera o andar com ela.
import math
P = globals().get("P", {})
F = r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\andar_onca3.py"
def suave(need, T):
    M = [max(need[(i + k) % T] for k in range(-2, 3)) for i in range(T)]          # janela de máximo
    w = [math.exp(-(k / 1.6) ** 2) for k in range(-6, 7)]
    G = [sum(M[(i + k) % T] * w[k + 6] for k in range(-6, 7)) / sum(w) for i in range(T)]
    return [max(g, n) for g, n in zip(G, need)]
ns = dict(P); ns["DROPF"] = None; ns["DROPT"] = None; ns["REP"] = 1
for it in range(globals().get('ITS', 3)):
    exec(open(F, encoding="utf-8").read(), ns)
    T = ns["T"]
    if it == 0: RF, RT = [0.0] * T, [0.0] * T
    RF = [a + b for a, b in zip(RF, ns["NEED_F"])]; RT = [a + b for a, b in zip(RT, ns["NEED_T"])]
    DF, DT = suave(RF, T), suave(RT, T)
    if globals().get('NIVELADO', True): DT = [max(a, b) for a, b in zip(DF, DT)]   # costas retas: o corpo desce inteiro
    ns = dict(P); ns["DROPF"] = DF; ns["DROPT"] = DT; ns["REP"] = 1
ns["REP"] = globals().get("REP_FINAL", 4)
exec(open(F, encoding="utf-8").read(), ns)
print("QUEDA frente (mm)", [round(x * 1000) for x in DF]); print("QUEDA trás (mm)", [round(x * 1000) for x in DT])
