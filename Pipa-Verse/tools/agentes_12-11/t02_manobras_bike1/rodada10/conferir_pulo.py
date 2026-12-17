# t02 rodada10 (13/11) — confere os 2 bunny hops no registro quadro a quadro da prova10 (play_prova10.txt). Só lê o arquivo.
# Uso: python conferir_pulo.py [arquivo]   (60 quadros/s, relógio fixo 1/60 da prova)
# Correções da conferência da rodada9 (Fase J): (a) a janela do toque ia 1 quadro além do q33 (q33→34 é a 60 q/s DE PROPÓSITO) e a da
# decolagem pegava o 1º quadro no ar; (b) "quadril" era sobre o CHÃO, então contava o pulo físico (decolar +97 mm, cair no toque);
# agora a pose é medida por quadB = quadril − raiz da bike; (c) rodas×chão é relativo às rodas no chão no próprio pulo (q ≥ 34): a
# raiz da BMX deixa as rodas ~18 mm acima do chão do colisor em TODO quadro no chão, inclusive pedalando (não é do pulo).
#  ENTRADA+DECOLAGEM (do quadro antes do Espaço até o último quadro no chão): ΔqP ≤ 0,51/q (30 q/s = clipe aprovado), Δcotovelo ≤ 20°/q,
#    Δjoelho ≤ 10°/q, ΔquadB ≤ 30 mm/q.    Fase J: entrada Δjoelho 15–25°/q (agachar a 60 q/s + mistura de 0,08 s).
#  TOQUE (quadro antes do toque até qP = 33): clipe não anda no quadro do toque, ΔqP ≤ 0,51/q, Δcotovelo ≤ 20°/q (o clipe aprovado a
#    30 q/s dá 17–18°/q aqui: q30→31 = 19,6° e q31→32 = 23,4° de antebraço por quadro do clipe), Δjoelho ≤ 10°/q, ΔquadB ≤ 30 mm/q,
#    rodas (q < 31) − a mesma roda no chão do mesmo pulo ≤ +8 mm e roda×chão ≥ −1 mm (nunca dentro).
#  FIM DO CLIPE (pul 1→0): Δguidão ≤ 3,4°/q e Δcotovelo ≤ 15°/q nos 10 quadros seguintes (rodada8).
import re, sys, os, math, statistics
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
arq = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "play_prova10.txt")
rx = re.compile(r"^(\d+,\d+)s q\d+ .*?tecla=(\S+).*?pul=(\d) ar=(\d).*?mão×manopla=(\d+)mm \| joelho E/D (\d+)/(\d+) cotovelo E/D (\d+)/(\d+) guid=(\S+) qP=(\S+) sai=\S+ quad=(\S+) rodaT=(\S+) rodaF=(\S+) quadB=(\S+)")
def f(s):
    try: return float(s.replace(",", "."))
    except ValueError: return float("nan")
R = []
for l in open(arq, encoding="utf-8"):
    m = rx.match(l)
    if not m: continue
    g = m.groups()
    R.append(dict(t=g[0], tecla=g[1], pul=g[2] == "1", ar=g[3] == "1", jE=int(g[5]), jD=int(g[6]), cE=int(g[7]), cD=int(g[8]),
                  guid=f(g[9]), qP=f(g[10]), rT=f(g[12]), rF=f(g[13]), qB=f(g[14])))
if not R: print("PROVA INVÁLIDA: registro sem linhas da prova10"); sys.exit(2)
def deltas(jan):
    par = list(zip(jan, jan[1:]))
    dq = [b["qP"] - a["qP"] for a, b in par if a["pul"] and b["pul"]]
    dc = [max(abs(b["cE"] - a["cE"]), abs(b["cD"] - a["cD"])) for a, b in par]
    dj = [max(abs(b["jE"] - a["jE"]), abs(b["jD"] - a["jD"])) for a, b in par]
    dh = [abs(b["qB"] - a["qB"]) * 1000 for a, b in par]
    return dq or [0.0], dc, dj, dh
def linha(jan, nome):
    print(f"  {nome} {jan[0]['t']}–{jan[-1]['t']} s ({len(jan)} quadros):")
    print("     qP      " + " ".join(f"{r['qP']:5.2f}" if r["pul"] else "  ped" for r in jan))
    print("     cot E/D " + " ".join(f"{r['cE']}/{r['cD']}" for r in jan))
    print("     joe E/D " + " ".join(f"{r['jE']}/{r['jD']}" for r in jan))
    print("     quadB   " + " ".join(f"{r['qB']:.3f}" for r in jan))
ok_dec = ok_toq = ok_fim = True; npulo = nfim = 0
for i in range(1, len(R)):
    a, b = R[i - 1], R[i]
    if b["pul"] and not a["pul"]:
        npulo += 1; print(f"pulo {npulo} (Espaço em {b['t']} s):")
        e = i
        while e < len(R) and R[e]["pul"] and not R[e]["ar"]: e += 1
        jan = R[i - 1:e]                                   # pedalando → último quadro no chão (o 1º no ar é o impulso físico)
        linha(jan, "ENTRADA+DECOLAGEM")
        dq, dc, dj, dh = deltas(jan)
        ok = max(dq) <= 0.51 and max(dc) <= 20 and max(dj) <= 10 and max(dh) <= 30
        print(f"     ΔqP máx {max(dq):.2f}/q (≤ 0,51) | Δcotovelo máx {max(dc)}°/q (≤ 20) | Δjoelho máx {max(dj)}°/q (≤ 10) | ΔquadB máx {max(dh):.0f} mm/q (≤ 30) → {'OK' if ok else 'ESTALO'}")
        ok_dec &= ok
    if a["ar"] and not b["ar"] and b["pul"]:
        e = i
        while e < len(R) and R[e]["pul"] and R[e]["qP"] < 32.99: e += 1
        jan = R[i - 1:min(len(R), e + 1)]
        linha(jan, "TOQUE no chão (ar 1→0)")
        dq, dc, dj, dh = deltas(jan[1:])                   # ritmo só no chão
        _, dc0, dj0, dh0 = deltas(jan)
        bT = [r["rT"] for r in R[e:e + 12] if r["pul"] and not r["ar"] and r["qP"] >= 33.99 and not math.isnan(r["rT"])]
        bF = [r["rF"] for r in R[e:e + 12] if r["pul"] and not r["ar"] and r["qP"] >= 33.99 and not math.isnan(r["rF"])]
        rbT = statistics.median(bT) if bT else float("nan"); rbF = statistics.median(bF) if bF else float("nan"); rb = (rbT + rbF) / 2
        sob = [r["rT"] - rbT for r in jan[1:] if r["qP"] < 31.01] + [r["rF"] - rbF for r in jan[1:] if r["qP"] < 31.01]
        absm = min([x for r in jan[1:] if r["qP"] < 31.01 for x in (r["rT"], r["rF"])] or [float("nan")])
        rod = [x for x in sob if not math.isnan(x)]
        anda = b["qP"] - a["qP"] if a["qP"] >= 30.49 else 0.0   # no toque o clipe pode SUBIR até q30,5 (segura no ar), não passar dele
        ok = b["qP"] <= 30.51 and max(dq) <= 0.51 and max(dc0) <= 20 and max(dj0) <= 10 and max(dh0) <= 30 and rod and max(rod) <= 8 and absm >= -1
        print(f"     clipe no toque {a['qP']:.2f}→{b['qP']:.2f} (≤ 30,50) | ΔqP máx no chão {max(dq):.2f}/q (≤ 0,51) | Δcotovelo máx {max(dc0)}°/q (≤ 20) | "
              f"Δjoelho máx {max(dj0)}°/q (≤ 10) | ΔquadB máx {max(dh0):.0f} mm/q (≤ 30) | rodas (q < 31) − rodas no chão ({rb:.1f} mm) "
              f"{min(rod) if rod else float('nan'):.1f}…{max(rod) if rod else float('nan'):.1f} mm (acima ≤ 8) e roda×chão mín {absm:.1f} mm (nunca dentro: ≥ −1) → {'OK' if ok else 'ESTALO'}")
        ok_toq &= ok
    if a["pul"] and not b["pul"]:
        nfim += 1
        jan = R[i - 1:i + 11]
        dg = [abs(y["guid"] - x["guid"]) for x, y in zip(jan, jan[1:]) if not (math.isnan(x["guid"]) or math.isnan(y["guid"]))]
        dc = [max(abs(y["cE"] - x["cE"]), abs(y["cD"] - x["cD"])) for x, y in zip(jan, jan[1:])]
        ok = (not dg or max(dg) <= 3.4) and max(dc) <= 15
        print(f"  FIM do clipe (pul 1→0) {b['t']} s: Δguidão máx {max(dg) if dg else float('nan'):.1f}°/q (≤ 3,4) | Δcotovelo máx {max(dc)}°/q (≤ 15) → {'OK' if ok else 'ESTALO'}")
        ok_fim &= ok
if npulo < 2 or nfim < 2: print(f"PROVA INCOMPLETA: {npulo} pulo(s), {nfim} fim(ns) no registro (esperado 2)"); sys.exit(2)
print(f"ENTRADA+DECOLAGEM: {'SEM ESTALO' if ok_dec else 'ESTALO'} | TOQUE NO CHÃO: {'SEM ESTALO' if ok_toq else 'ESTALO'} | FIM DO CLIPE: {'SEM ESTALO' if ok_fim else 'ESTALO'}")
sys.exit(0 if ok_dec and ok_toq and ok_fim else 1)
