# t02 rodada11 (13/11) — patch por TRECHO ÚNICO no Pedalar.cs JÁ com a rodada10. Uso: python patch11.py <Pedalar.cs>
# ENTRADA do bunny hop (Fase L: Δjoelho 29°/q em q7,5→q11). NÃO é o clipe aprovado: em q7→q11 o joelho do clipe muda 1,7–3,3° por
# quadro do clipe (≤ 1,7°/q a 30 q/s). É o PEDIVELA: na entrada ele corre até a horizontal (thetaPulo, até 1 volta para a frente) a
# π·1,05/tempoEntradaPulo = 41 rad/s (39°/quadro, 3,6× a cadência máxima de 110 rpm), e o joelho da pose do pedalar segue o pedivela
# durante a mistura pedalar→pulo. Correção: o pedivela vai à horizontal no máximo na cadência máxima do pedalar (CADENCIA_MAX, 11,5 rad/s,
# ~11°/quadro — nunca mais rápido do que ele pedala) e a mistura dura o tempo que o pedivela leva para chegar (mín. o agachar, 0,133 s).
import sys
p = sys.argv[1]; s = open(p, encoding="utf-8-sig", newline="").read()
if "rodada11" in s: print("JA_APLICADO"); sys.exit(0)
if "rodada10" not in s: print("NAO: o Pedalar.cs não tem a rodada10"); sys.exit(1)
T = [
 ("bool pulando, noAr, decolou; float qPulo, hPulo, saiPulo, thetaPulo, tAr, tVoo;",
  "bool pulando, noAr, decolou; float qPulo, hPulo, saiPulo, thetaPulo, tAr, tVoo, tEntraPulo = 0.133f;", 1),
 ("thetaPulo = theta + Mathf.Repeat(THETA_PULO - theta, 2f * Mathf.PI);          // pedais na horizontal, sem voltar o pedivela",
  "thetaPulo = theta + Mathf.Repeat(THETA_PULO - theta, 2f * Mathf.PI);          // pedais na horizontal, sem voltar o pedivela\n"
  "                tEntraPulo = Mathf.Max((Q_AGACHA - Q_INICIO_PULO) / QPS_CLIPE, (thetaPulo - theta) / CADENCIA_MAX);   // t02 13/11 rodada11: a mistura dura o caminho do pedivela", 1),
 ("theta = Mathf.MoveTowards(theta, thetaPulo, (pulando ? Mathf.PI * 1.05f / Mathf.Max(0.02f, aj.tempoEntradaPulo) : CADENCIA_MAX * 1.5f) * dt);",
  "theta = Mathf.MoveTowards(theta, thetaPulo, (pulando ? CADENCIA_MAX : CADENCIA_MAX * 1.5f) * dt);   // t02 13/11 rodada11: no pulo o pedivela vai à horizontal na cadência máx. do pedalar (era 41 rad/s = 39°/quadro: joelho 29°/q)", 1),
 ("Mathf.Max(aj.tempoEntradaPulo, (Q_AGACHA - Q_INICIO_PULO) / QPS_CLIPE)",
  "Mathf.Max(aj.tempoEntradaPulo, tEntraPulo)", 1),
]
for a, b, n in T:
    c = s.count(a)
    if c != n: print("TRECHO MUDOU (%d x, esperado %d): %s" % (c, n, a[:80])); sys.exit(1)
    s = s.replace(a, b)
open(p, "w", encoding="utf-8-sig", newline="").write(s); print("ok")
