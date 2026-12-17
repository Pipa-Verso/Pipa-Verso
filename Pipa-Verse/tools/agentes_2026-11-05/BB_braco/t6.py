ETAPA = "nada"
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/pegar_cima.py", encoding="utf-8").read())
p = PRM
for th in range(0, 360, 30):
    REL = hrel_novo(float(th), 0.0, SOBE_CHAO).inverted(); K = chaves(p)
    Mf, err = montar(F_PEGA, p, K); c1 = cruzando(Mf); t1 = TORCAO[M_]
    Mf2, err2 = montar(F_TOQUE + 2, p, K); c2 = cruzando(Mf2)
    print(th, "err", round(err * 1000), "cruza_pega", c1, "cruza_toque", c2, "torcao", round(t1), "punho", round(BIO.medir()["Right_punho"]), flush=True)
