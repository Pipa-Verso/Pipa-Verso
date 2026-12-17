import time
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/hold_lib.py", encoding="utf-8").read())
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/dedos_lib.py", encoding="utf-8").read())
montar_cima(0, dict(dist=0.30, desce=0.12, lat=0.0, th=0, phi=30, sobe=0.012, cot_fora=0.25, cot_baixo=0.35))
t0 = time.time(); out = []
for f0 in ([45, 45, 20, 20, 20, 20, 40, 40, 40, 0, 0], [45, 45, 20, 10, 10, 10, 40, 40, 40, 0, 0], [45, 45, 20, 20, 20, 20, 20, 20, 40, 25, 20], [45, 45, 20, 0, 0, 0, 40, 20, 40, 0, 0]):
    melhor, fb = nota_dedos(f0), list(f0)
    passo = [8, 8, 8, 10, 10, 10, 8, 8, 8, 8, 8]
    for rodada in range(10):
        for k in range(11):
            for s in (1, -1):
                f = list(fb); f[k] += s * passo[k]; n = nota_dedos(f)
                if n < melhor: melhor, fb = n, f
        passo = [p * 0.65 for p in passo]
    out.append((melhor, fb)); print(round(melhor, 4), [round(x, 1) for x in fb], nota_dedos(fb, True)[1])
out.sort(key=lambda x: x[0]); json.dump(out[0][1], open(BB + "/dedos.json", "w")); print("%.0fs" % (time.time() - t0))
