import time
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/hold_lib.py", encoding="utf-8").read())
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/dedos_lib.py", encoding="utf-8").read())
montar_cima(0, dict(dist=0.30, desce=0.12, lat=0.0, th=0, phi=30, sobe=0.012, cot_fora=0.25, cot_baixo=0.35))
t0 = time.time(); res = []
for idx in ((15, 20, 10), (30, 35, 15), (45, 45, 20)):
  for t1x in (-20, 0, 20, 40, 60, 80):
    for t1y in (-40, -20, 0, 20, 40):
      for t1z in (-40, -20, 0, 20, 40):
        for t2 in (0, 25):
            f = [idx[0], idx[1], idx[2], idx[0], idx[0], idx[0], t1x, t1y, t1z, t2, t2 * 0.8]
            por_dedos(f); r = pinca_pe(); pn, hd = palma()
            res.append((r["gap"], f, round(abs(r["n"].dot(hd)), 2), round(r["n"].dot(pn), 2)))
res.sort(key=lambda x: x[0])
for g, f, cm, cp in res[:15]: print(round(g * 1000, 1), f, cm, cp)
print("%.0fs" % (time.time() - t0))
