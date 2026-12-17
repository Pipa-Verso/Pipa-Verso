ETAPA = "nada"
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/pegar_cima.py", encoding="utf-8").read())
for e in (-0.10, 0.05):
    q = dict(PRM); q["e"] = e; n, d = avaliar(q, True); print(e, round(n, 2), d, "torcao", TORCAO)
