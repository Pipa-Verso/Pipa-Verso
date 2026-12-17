import time
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/hold_lib.py", encoding="utf-8").read())
exec(open(BB + "/cima_lib.py", encoding="utf-8").read())
corpo3(0); REL_C = rel_cima(); t0 = time.time()
K = ["dist", "desce", "lat", "yaw", "pitch", "cot_fora", "cot_baixo"]
melhor, vb = None, None
for desce in (0.10, 0.13):
    for lat in (0.02, 0.05):
        for cf in (0.1, 0.3, 0.5):
            for cb in (0.15, 0.35):
                v = dict(dist=0.25, desce=desce, lat=lat, yaw=0, pitch=0, cot_fora=cf, cot_baixo=cb); n = nota_c(v)
                if melhor is None or n < melhor: melhor, vb = n, v
print("grade", round(melhor, 3), vb, "%.0fs" % (time.time() - t0))
passo = dict(dist=0.03, desce=0.03, lat=0.03, yaw=10, pitch=10, cot_fora=0.1, cot_baixo=0.1)
for rodada in range(9):
    for k in K:
        for s in (1, -1):
            v = dict(vb); v[k] += s * passo[k]; n = nota_c(v)
            if n < melhor: melhor, vb = n, v
    passo = {k: p * 0.65 for k, p in passo.items()}
print("final", round(melhor, 3), {k: round(x, 3) for k, x in vb.items()})
print(nota_c(vb, True)[1], "%.0fs" % (time.time() - t0))
json.dump(vb, open(BB + "/cima.json", "w"))
