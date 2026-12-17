# t02 rodada9 (13/11) — confere os 2 bunny hops no registro quadro a quadro da prova9 (play_prova9.txt). Só lê o arquivo; não toca no Unity.
# Uso: python conferir_pulo.py [arquivo]
# Três janelas por pulo (60 quadros/s, relógio fixo 1/60 da prova):
#  DECOLAGEM (pop q11→q16, do quadro antes do q11 até o 1º quadro no ar) — CRITÉRIO rodada9: ritmo do clipe ≤ o do clipe aprovado (ΔqP ≤ 0,51/quadro =
#    30 q/s; antes 75 q/s = 1,25/quadro) e Δcotovelo ≤ 20°/q (o próprio clipe aprovado tem 36°/quadro-de-clipe no q12→13 = 18° por quadro de
#    jogo a 30 q/s), Δjoelho ≤ 10°/q, Δquadril ≤ 30 mm/q. Fase H: 32–36°/quadro.
#  TOQUE NO CHÃO (ar 1→0) até qP ≥ 33 — CRITÉRIO rodada9: o clipe NÃO anda no quadro do toque, ΔqP ≤ 0,51/q, Δcotovelo ≤ 15°/q,
#    Δjoelho ≤ 10°/q, Δquadril ≤ 30 mm/q, rodas × chão sem entrar (≥ −1 mm) e sem flutuar (≤ 8 mm). Fase H: 174→116° (−58°), quadril −10 cm.
#  FIM DO CLIPE (pul 1→0) — critério da rodada8 mantido: Δguidão ≤ 3,4°/q e Δcotovelo ≤ 15°/q nos 10 quadros seguintes.
import re, sys, os, math
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
arq = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "play_prova9.txt")
rx = re.compile(r"^(\d+,\d+)s q\d+ .*?tecla=(\S+).*?pul=(\d) ar=(\d).*?mão×manopla=(\d+)mm \| joelho E/D (\d+)/(\d+) cotovelo E/D (\d+)/(\d+) guid=(\S+) qP=(\S+) sai=\S+ quad=(\S+) rodaT=(\S+) rodaF=(\S+)")
def f(s):
    try: return float(s.replace(",", "."))
    except ValueError: return float("nan")
R = []
for l in open(arq, encoding="utf-8"):
    m = rx.match(l)
    if not m: continue
    g = m.groups()
    R.append(dict(t=g[0], tecla=g[1], pul=g[2] == "1", ar=g[3] == "1", mao=int(g[4]), jE=int(g[5]), jD=int(g[6]), cE=int(g[7]), cD=int(g[8]),
                  guid=f(g[9]), qP=f(g[10]), quad=f(g[11]), rT=f(g[12]), rF=f(g[13])))
if not R: print("PROVA INVÁLIDA: registro sem linhas da prova9"); sys.exit(2)
def deltas(jan):
    par = list(zip(jan, jan[1:]))
    dq = [b["qP"] - a["qP"] for a, b in par]
    dc = [max(abs(b["cE"] - a["cE"]), abs(b["cD"] - a["cD"])) for a, b in par]
    dj = [max(abs(b["jE"] - a["jE"]), abs(b["jD"] - a["jD"])) for a, b in par]
    dh = [abs(b["quad"] - a["quad"]) * 1000 for a, b in par if not (math.isnan(a["quad"]) or math.isnan(b["quad"]))]
    return dq, dc, dj, dh
def linha(jan, nome):
    print(f"  {nome} {jan[0]['t']}–{jan[-1]['t']} s ({len(jan)} quadros):")
    print("     qP      " + " ".join(f"{r['qP']:5.2f}" for r in jan))
    print("     cot E/D " + " ".join(f"{r['cE']}/{r['cD']}" for r in jan))
    print("     joe E/D " + " ".join(f"{r['jE']}/{r['jD']}" for r in jan))
    print("     quadril " + " ".join(f"{r['quad']:.3f}" for r in jan))
ok_dec = ok_toq = ok_fim = True; npulo = 0; nfim = 0
i = 1
while i < len(R):
    a, b = R[i - 1], R[i]
    if b["pul"] and not a["pul"]:
        npulo += 1; print(f"pulo {npulo} (começa {b['t']} s, tecla {b['tecla']}):")
        # DECOLAGEM: do 1º quadro com qP ≥ 11 (pop) até 2 quadros depois do 1º no ar
        k = i
        while k < len(R) and R[k]["pul"] and not R[k]["ar"] and R[k]["qP"] < 11: k += 1
        e = k
        while e < len(R) and R[e]["pul"] and not R[e]["ar"]: e += 1
        jan = R[max(i, k - 1):min(len(R), e + 1)]
        if len(jan) > 1:
            linha(jan, "DECOLAGEM")
            dq, dc, dj, dh = deltas(jan)
            dq_chao = dq[:-1] or dq
            ok = max(dq_chao) <= 0.51 and max(dc) <= 20 and max(dj) <= 10 and (not dh or max(dh) <= 30)
            print(f"     ΔqP máx no chão {max(dq_chao):.2f}/q (≤ 0,51) | Δcotovelo máx {max(dc)}°/q (≤ 20) | Δjoelho máx {max(dj)}°/q (≤ 10) | Δquadril máx {max(dh) if dh else float('nan'):.0f} mm/q (≤ 30) → {'OK' if ok else 'ESTALO'}")
            ok_dec &= ok
            # NO AR (informativo, não é critério da rodada9): o clipe q16→q31 segue o tempo real do voo (Pedalar.cs:420)
            v = e
            while v < len(R) and R[v]["ar"]: v += 1
            ar = R[e:v]
            if len(ar) > 2:
                dqa, dca, _, _ = deltas(ar)
                print(f"     (informativo) NO AR {len(ar)} quadros: ritmo do clipe {sum(x for x in dqa if x > 0) / (len(ar) - 1) * 60:.0f} q/s (aprovado 30) | Δcotovelo máx {max(dca)}°/q")
    if a["ar"] and not b["ar"] and b["pul"]:
        # TOQUE: quadro antes do toque até qP ≥ 33 (+1)
        e = i
        while e < len(R) and R[e]["pul"] and R[e]["qP"] < 33: e += 1
        jan = R[i - 1:min(len(R), e + 2)]
        linha(jan, "TOQUE no chão (ar 1→0)")
        dq, dc, dj, dh = deltas(jan)
        anda = b["qP"] - a["qP"]
        rodas = [(r["rT"], r["rF"]) for r in jan[1:] if r["pul"] and not r["ar"] and r["qP"] < 31.01]
        rmin = min([min(x) for x in rodas if not any(map(math.isnan, x))] or [float("nan")])
        rmax = max([max(x) for x in rodas if not any(map(math.isnan, x))] or [float("nan")])
        ok = abs(anda) <= 0.01 and max(dq) <= 0.51 and max(dc) <= 15 and max(dj) <= 10 and (not dh or max(dh) <= 30) and not (rmin < -1 or rmax > 8)
        print(f"     clipe no quadro do toque {a['qP']:.2f}→{b['qP']:.2f} (não anda) | ΔqP máx {max(dq):.2f}/q (≤ 0,51) | Δcotovelo máx {max(dc)}°/q (≤ 15) | "
              f"Δjoelho máx {max(dj)}°/q (≤ 10) | Δquadril máx {max(dh) if dh else float('nan'):.0f} mm/q (≤ 30) | rodas×chão (q < 31) {rmin:.1f}…{rmax:.1f} mm (−1…8) → {'OK' if ok else 'ESTALO'}")
        ok_toq &= ok
    if a["pul"] and not b["pul"]:
        nfim += 1
        jan = R[i - 1:i + 11]
        dg = [abs(y["guid"] - x["guid"]) for x, y in zip(jan, jan[1:]) if not (math.isnan(x["guid"]) or math.isnan(y["guid"]))]
        dc = [max(abs(y["cE"] - x["cE"]), abs(y["cD"] - x["cD"])) for x, y in zip(jan, jan[1:])]
        ok = (not dg or max(dg) <= 3.4) and max(dc) <= 15
        print(f"  FIM do clipe (pul 1→0) {b['t']} s: Δguidão máx {max(dg) if dg else float('nan'):.1f}°/q (≤ 3,4) | Δcotovelo máx {max(dc)}°/q (≤ 15) → {'OK' if ok else 'ESTALO'}")
        ok_fim &= ok
    i += 1
if npulo < 2 or nfim < 2: print(f"PROVA INCOMPLETA: {npulo} pulo(s), {nfim} fim(ns) no registro (esperado 2)"); sys.exit(2)
print(f"DECOLAGEM: {'SEM ESTALO' if ok_dec else 'ESTALO'} | TOQUE NO CHÃO: {'SEM ESTALO' if ok_toq else 'ESTALO'} | FIM DO CLIPE (rodada8): {'SEM ESTALO' if ok_fim else 'ESTALO'}")
sys.exit(0 if ok_dec and ok_toq and ok_fim else 1)
