ETAPA = "nada"
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/pegar_cima.py", encoding="utf-8").read())
import time; t0 = time.time()
def av(q, det=False):
    global REL
    REL = hrel_novo(q["th"], q.get("phi", 0.0), SOBE_CHAO).inverted()
    r = avaliar(q, det); K = chaves(dict(q, dz0=q.get("dz0", 0.06)))
    Mf, err = montar(F_PEGA, q, K); cz = cruzando(Mf)
    n = (r[0] if det else r) + cz * 0.2
    return (n, r[1], cz, round(TORCAO[M_])) if det else n
p = dict(PRM); p["th"] = 240.0; p["phi"] = 0.0; melhor, mp = None, None
for th in (240.0, 270.0, 300.0, 330.0):
    for psi in (-45, -15, 15, 45):
        q = dict(p); q.update(th=th, psi=psi); n = av(q)
        print("grade", th, psi, round(n, 2), flush=True)
        if melhor is None or n < melhor: melhor, mp = n, q
print("GRADE", {k: round(v, 3) for k, v in mp.items()}, av(mp, True), "%.0fs" % (time.time() - t0))
p = mp
passos = dict(th=12.0, phi=10.0, d=0.04, e=0.04, psi=12.0, DH=0.05, HB=0.04, TP=8.0, TS=3.0, JOE=0.03, SH=5.0, beta=6.0, LAT=5.0)
LIM = dict(th=(180, 360), phi=(-25, 25), d=(0.18, 0.70), e=(-0.40, 0.40), psi=(-150, 150), DH=(0.05, 0.50), HB=(0.0, 0.30), TP=(0, 95), TS=(0, 20), JOE=(0, 0.12), SH=(0, 22), beta=(18, 70), LAT=(0, 28))
for rodada in range(4):
    for k in passos:
        for sgn in (1, -1):
            q = dict(p); q[k] = min(LIM[k][1], max(LIM[k][0], q[k] + sgn * passos[k])); n = av(q)
            if n < melhor: melhor, p = n, q
    passos = {k: v * 0.6 for k, v in passos.items()}
json.dump(p, open(PRM_ARQ, "w"))
print("PRM", {k: round(v, 3) for k, v in p.items()}); print("NOTA", av(p, True), "%.0fs" % (time.time() - t0))
