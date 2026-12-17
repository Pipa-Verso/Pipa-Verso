import time
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/hold_lib.py", encoding="utf-8").read())
exec(open(BB + "/cima_lib.py", encoding="utf-8").read())
corpo3(0); REL_C = rel_cima()
for lat in (0.0, 0.05):
  for yaw in (0, 25):
    for cf, cb in ((0.0, 0.35), (0.25, 0.35), (0.5, 0.2), (0.5, 0.0), (0.25, 0.0)):
        v = dict(dist=0.30, desce=0.12, lat=lat, yaw=yaw, pitch=0, cot_fora=cf, cot_baixo=cb)
        n, d = nota_c(v, True); print(lat, yaw, cf, cb, round(n, 2), {k: d[k] for k in ("err_mm", "punho", "punho_lat", "torcao", "cotovelo", "dedos_vs_vertical", "cruzando", "corpo")})
