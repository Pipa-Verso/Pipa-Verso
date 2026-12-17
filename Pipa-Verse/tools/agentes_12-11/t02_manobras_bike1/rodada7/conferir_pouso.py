# t02 rodada7 — confere o POUSO dos 2 bunny hops no registro quadro a quadro (play_prova7.txt; serve também para o play_prova6.txt,
# que não tem guid=). Uso: python conferir_pouso.py [arquivo]. Só lê o arquivo; não toca no Unity.
# CRITÉRIO (estalo): nos 10 quadros depois do pouso (pul 1→0) o guidão anda ≤ 3,4° por quadro (200°/s × 1/60 s, a velocidade máxima
# do guidão no chão) e o cotovelo muda ≤ 15° por quadro. Prova6 (antes): cotovelo de fora +26° e +18° nos 2 primeiros quadros.
import re, sys, os
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
arq = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "play_prova7.txt")
rx = re.compile(r"^(\d+,\d+)s q\d+ .*?tecla=(\S+).*?pul=(\d) ar=(\d).*?mão×manopla=(\d+)mm \| joelho E/D \S+ cotovelo E/D (\d+)/(\d+)(?: guid=(\S+))?")
f = lambda s: float(s.replace(",", "."))
rows = [m.groups() for l in open(arq, encoding="utf-8") for m in [rx.match(l)] if m]
LIM_G, LIM_C = 3.4, 15.0
falhou, pousos = False, 0
for i in range(1, len(rows)):
    if rows[i - 1][2] == "1" and rows[i][2] == "0":
        pousos += 1
        jan = rows[i - 1:i + 11]
        dg = [abs(f(b[7]) - f(a[7])) for a, b in zip(jan, jan[1:]) if a[7] and b[7] and a[7] != "NaN" and b[7] != "NaN"]
        dc = [max(abs(int(b[5]) - int(a[5])), abs(int(b[6]) - int(a[6]))) for a, b in zip(jan, jan[1:])]
        mao = [int(r[4]) for r in jan]
        gtxt = " ".join(r[7] or "?" for r in jan)
        ok = (not dg or max(dg) <= LIM_G) and max(dc) <= LIM_C
        falhou |= not ok
        print(f"pouso {pousos} em {rows[i][0]} s (tecla {rows[i][1]}): guidão {gtxt}")
        print(f"   Δguidão máx/quadro {max(dg) if dg else float('nan'):.1f}° (≤ {LIM_G}) | Δcotovelo máx/quadro {max(dc)}° (≤ {LIM_C:.0f}) | mão×manopla {min(mao)}–{max(mao)} mm → {'OK' if ok else 'ESTALO'}")
if pousos < 2: print(f"PROVA INCOMPLETA: {pousos} pouso(s) no registro (esperado 2)"); sys.exit(2)
print("POUSO SEM ESTALO" if not falhou else "ESTALO NO POUSO"); sys.exit(1 if falhou else 0)
