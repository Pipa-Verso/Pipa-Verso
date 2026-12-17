import time
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/hold_lib.py", encoding="utf-8").read())
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/dedos_lib.py", encoding="utf-8").read())
montar_cima(0, dict(dist=0.30, desce=0.12, lat=0.0, th=0, phi=30, sobe=0.012, cot_fora=0.25, cot_baixo=0.35))
t0 = time.time(); f0 = [8, 10, 5, 8, 10, 12, 35, 10, -2, -4.5, -3.6]
print("inicial", nota_dedos(f0, True), "%.2fs" % (time.time() - t0))
print("VT3", len(VT3), "VI3", len(VI3))
melhor, fb = None, f0
for t1x in (20, 35, 50, 65):
    for t1z in (-30, -10, 10, 30):
        for t2 in (0, 20, 40):
            f = list(f0); f[6], f[8], f[9], f[10] = t1x, t1z, t2, t2 * 0.8
            n = nota_dedos(f)
            if melhor is None or n < melhor: melhor, fb = n, f
print("grade", round(melhor, 4), fb, nota_dedos(fb, True)[1], "%.0fs" % (time.time() - t0))
passo = [6, 6, 6, 6, 6, 6, 8, 8, 8, 8, 8]
for rodada in range(8):
    for k in range(11):
        for s in (1, -1):
            f = list(fb); f[k] += s * passo[k]; n = nota_dedos(f)
            if n < melhor: melhor, fb = n, f
    passo = [p * 0.65 for p in passo]
print("final", round(melhor, 4), [round(x, 1) for x in fb], nota_dedos(fb, True)[1], "%.0fs" % (time.time() - t0))
json.dump(fb, open(BB + "/dedos.json", "w"))
