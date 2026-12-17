ETAPA = "nada"
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/pegar_cima.py", encoding="utf-8").read())
import time; t0 = time.time()
p = dict(PRM); melhor, mp = None, None
for psi in (-120, -90, -60, -30, 0, 30, 60, 90, 120):
    for e in (-0.12, 0.0, 0.12):
        for d in (0.28, 0.40):
            q = dict(p); q.update(d=d, e=e, psi=psi); n = avaliar(q)
            if melhor is None or n < melhor: melhor, mp = n, q
            print("grade", psi, e, d, round(n, 2), flush=True)
print("GRADE", {k: round(v, 3) for k, v in mp.items()}, avaliar(mp, True), "%.0fs" % (time.time() - t0))
p = mp
passos = dict(d=0.05, e=0.05, psi=15.0, DH=0.06, HB=0.05, TP=10.0, TS=4.0, JOE=0.04, SH=6.0, beta=8.0, LAT=6.0)
LIM = dict(d=(0.18, 0.70), e=(-0.40, 0.40), psi=(-150, 150), DH=(0.05, 0.50), HB=(0.0, 0.30), TP=(0, 95), TS=(0, 20), JOE=(0, 0.12), SH=(0, 22), beta=(18, 70), LAT=(0, 28))
for rodada in range(3):
    for k in passos:
        for sgn in (1, -1):
            q = dict(p); q[k] = min(LIM[k][1], max(LIM[k][0], q[k] + sgn * passos[k])); n = avaliar(q)
            if n < melhor: melhor, p = n, q
    passos = {k: v * 0.6 for k, v in passos.items()}
json.dump(p, open(PRM_ARQ, "w"))
print("PRM", {k: round(v, 3) for k, v in p.items()}); print("NOTA", avaliar(p, True), "%.0fs" % (time.time() - t0))
