import time
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/hold_lib.py", encoding="utf-8").read())
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/dedos_lib.py", encoding="utf-8").read())
montar_cima(0, dict(dist=0.30, desce=0.12, lat=0.0, th=0, phi=30, sobe=0.012, cot_fora=0.25, cot_baixo=0.35))
t0 = time.time(); out = []
for f0, a0 in (([15, 15, 8, 15, 25, 30, 40, 40, 40, 0, 0], [0, 0]), ([25, 25, 10, 25, 35, 40, 40, 40, 40, 10, 8], [10, 0]),
               ([10, 10, 5, 10, 20, 25, 30, 30, 30, 0, 0], [-10, 10]), ([35, 30, 15, 30, 40, 45, 40, 45, 40, 5, 5], [0, -10])):
    x = f0 + a0
    melhor = nota_dedos2(x[:11], x[11:])
    passo = [8] * 11 + [8, 8]
    for rodada in range(10):
        for k in range(13):
            for s in (1, -1):
                y = list(x); y[k] += s * passo[k]; n = nota_dedos2(y[:11], y[11:])
                if n < melhor: melhor, x = n, y
        passo = [p * 0.65 for p in passo]
    out.append((melhor, x)); print(round(melhor, 4), [round(v, 1) for v in x], nota_dedos2(x[:11], x[11:], True)[1])
out.sort(key=lambda z: z[0]); json.dump(out[0][1], open(BB + "/dedos2.json", "w")); print("%.0fs" % (time.time() - t0))
