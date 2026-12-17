ETAPA = "nada"
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/pegar_cima.py", encoding="utf-8").read())
REL = REL_C.copy(); PIN = Vector((W / 2 - CX, -H / 2 + SOBE, 0.0)); DEDOS_OK = {n: m.copy() for n, m in DEDOS_C.items()}; SOBE_CHAO = SOBE
for psi in (-60, -30, 0, 30, 60):
  for e in (-0.15, 0.0, 0.12):
    q = dict(PRM); q.update(psi=psi, e=e); n, d = avaliar(q, True); K = chaves(q); Mf, err = montar(F_PEGA, q, K)
    print(psi, e, round(n, 2), "cruza", cruzando(Mf), "torc", round(TORCAO[M_]), d["err_mm"], d["pulso"], d["corpo"], d["fora"], flush=True)
