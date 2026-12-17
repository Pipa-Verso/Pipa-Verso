# t02 rodada8 (avaliador Fase H, 13/11) — confere os 2 bunny hops no registro quadro a quadro (play_prova8.txt; serve para o play_prova7.txt).
# Só lê o arquivo; não toca no Unity. Uso: python conferir_pouso.py [arquivo]
# Duas janelas por pulo (a rodada7 só olhava a 1ª):
#  FIM DO CLIPE (pul 1→0, saída do pulo, o guidão volta ao esterço) — CRITÉRIO da rodada8: Δguidão ≤ 3,4°/quadro e Δcotovelo ≤ 15°/quadro
#    nos 10 quadros seguintes. Fase H: cotovelo de fora +16/+11/+17° com o guidão a 3,3°/quadro → ESTALO.
#  TOQUE NO CHÃO (ar 1→0, Pedalar.cs:430: qPulo salta para Q_POUSO e anda +1 no mesmo quadro) — MEDIDO e relatado (pendência separada,
#    ver relatorio.md "Fase H"): Fase H 174→116° (−58°) num quadro.
import re, sys, os
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
arq = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "play_prova8.txt")
rx = re.compile(r"^(\d+,\d+)s q\d+ .*?tecla=(\S+).*?pul=(\d) ar=(\d).*?mão×manopla=(\d+)mm \| joelho E/D (\d+)/(\d+) cotovelo E/D (\d+)/(\d+)(?: guid=(\S+))?(?: qP=(\S+))?")
f = lambda s: float(s.replace(",", "."))
rows = [m.groups() for l in open(arq, encoding="utf-8") for m in [rx.match(l)] if m]
LIM_G, LIM_C = 3.4, 15.0
def janela(i, nome):
    jan = rows[i - 1:i + 11]
    dg = [abs(f(b[9]) - f(a[9])) for a, b in zip(jan, jan[1:]) if a[9] and b[9] and "NaN" not in (a[9] + b[9])]
    dc = [max(abs(int(b[7]) - int(a[7])), abs(int(b[8]) - int(a[8]))) for a, b in zip(jan, jan[1:])]
    dj = [max(abs(int(b[5]) - int(a[5])), abs(int(b[6]) - int(a[6]))) for a, b in zip(jan, jan[1:])]
    mao = [int(r[4]) for r in jan]
    ok = (not dg or max(dg) <= LIM_G) and max(dc) <= LIM_C
    cot = " ".join(f"{r[7]}/{r[8]}" for r in jan[:6]); qp = " ".join(r[10] or "?" for r in jan[:6]); g = " ".join(r[9] or "?" for r in jan[:6])
    print(f"  {nome} em {rows[i][0]} s (tecla {rows[i][1]}): cotovelo E/D {cot} | guidão {g} | qP {qp}")
    print(f"     Δguidão máx {max(dg) if dg else float('nan'):.1f}°/q (≤ {LIM_G}) | Δcotovelo máx {max(dc)}°/q (≤ {LIM_C:.0f}) | Δjoelho máx {max(dj)}°/q | mão×manopla {min(mao)}–{max(mao)} mm → {'OK' if ok else 'ESTALO'}")
    return ok
fim_ok, toque_ok, nf, nt = True, True, 0, 0
for i in range(1, len(rows)):
    if rows[i - 1][3] == "1" and rows[i][3] == "0" and rows[i][2] == "1": nt += 1; print(f"pulo {nt}:"); toque_ok &= janela(i, "TOQUE no chão (ar 1→0)")
    if rows[i - 1][2] == "1" and rows[i][2] == "0": nf += 1; fim_ok &= janela(i, "FIM do clipe (pul 1→0)")
if nf < 2: print(f"PROVA INCOMPLETA: {nf} fim(ns) de pulo no registro (esperado 2)"); sys.exit(2)
print(f"FIM DO CLIPE (critério rodada8): {'SEM ESTALO' if fim_ok else 'ESTALO'} | TOQUE NO CHÃO (pendência separada): {'SEM ESTALO' if toque_ok else 'ESTALO'}")
sys.exit(0 if fim_ok else 1)
