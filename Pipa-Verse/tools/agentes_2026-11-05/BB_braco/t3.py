exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/hold_lib.py", encoding="utf-8").read())
for phi in (-30, 0, 30):
  for th in range(0, 360, 30):
    v = dict(dist=0.30, desce=0.12, lat=0.0, th=th, phi=phi, sobe=0.012, cot_fora=0.25, cot_baixo=0.35)
    Mf, err = montar_cima(0, v); tw, dob = pulso(M_); m = BIO.medir()
    print(phi, th, "err", round(err*1000), "punho", round(m["Right_punho"]), round(m["Right_punho_lat"]), "torc", round(TW[M_]), "cot", round(m["Right_cotovelo_flex"]), "vert", round(dedos_para_cima()))
