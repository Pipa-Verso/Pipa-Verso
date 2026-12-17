import time
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/hold_lib.py", encoding="utf-8").read())
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/dedos_lib.py", encoding="utf-8").read())
montar_cima(0, dict(dist=0.30, desce=0.12, lat=0.0, th=0, phi=30, sobe=0.012, cot_fora=0.25, cot_baixo=0.35))
t0 = time.time(); out = []
ini = [[45, 45, 20, 20, 20, 20, 40, 40, 40, 0, 0, 0, 0, 0], [33.9, 32.5, 20.6, 30, 12.5, 17.5, 48, 44.4, 40, 10, 30.1, 11.4, 8.1, 0],
       [45, 45, 20, 20, 20, 20, 40, 40, 40, 0, 0, 20, 0, 20], [30, 30, 15, 25, 30, 35, 40, 40, 40, 0, 0, -15, 0, -20]]
for x in ini:
    melhor = nota3(x); passo = [8] * 11 + [10, 10, 15]
    for rodada in range(10):
        for k in range(14):
            for s in (1, -1):
                y = list(x); y[k] += s * passo[k]; n = nota3(y)
                if n < melhor: melhor, x = n, y
        passo = [p * 0.65 for p in passo]
    out.append((melhor, x)); print(round(melhor, 4), [round(v, 1) for v in x], nota3(x, True)[1], "%.0fs" % (time.time() - t0))
out.sort(key=lambda z: z[0]); json.dump(out[0][1], open(BB + "/dedos3.json", "w"))
