# t02 rodada12 (15/11) — patch por TRECHO ÚNICO no Pedalar.cs JÁ com a rodada11. Uso: python patch12.py <Pedalar.cs>
# Prova11 (15/11 18:25): pulo 1 Δjoelho 11°/q (limite 10) em qP 12,5→13,5. Causa (simular_entrada.py, os 2 pulos do log reproduzidos
# com erro médio 2,2–2,4°): o pedivela ia SEMPRE para a frente até a horizontal; no pulo 1 ele estava 0,38 rad DEPOIS dela e dava
# quase uma volta (5,9 rad) a 11,5 rad/s, passando pelo trecho rápido do pedalar aprovado (q23→q28, 12–14° de joelho por quadro do
# clipe) com a mistura pela metade. Correção: (1) se a horizontal está até 162° para trás, o pedivela VOLTA (roda livre da BMX: o piloto
# nivela os pedais para trás antes do hop); (2) no pulo o pedivela gira a 0,75 × a cadência máx. (8,6 rad/s); (3) a mistura
# pedalar→pulo dura no mínimo 0,25 s (era 0,133 s; termina antes da decolagem, q16 = 0,30 s) ou o caminho do pedivela (máx. 0,40 s,
# antes ia até 0,55 s, quase no toque do chão). Simulado: pulo 1 6,1°/q, pulo 2 6,0°/q (±1,5 q de fase: ≤ 7,8°/q).
import sys
p = sys.argv[1]; s = open(p, encoding="utf-8-sig", newline="").read()
if "rodada12" in s: print("JA_APLICADO"); sys.exit(0)
if "rodada11" not in s: print("NAO: o Pedalar.cs não tem a rodada11"); sys.exit(1)
T = [
 ("        const float Q_INICIO_PULO = 7f, Q_AGACHA = 11f, QPS_CLIPE = 30f;",
  "        /// <summary>t02 15/11 rodada12: entrada do bunny hop — o pedivela volta à horizontal se ela está até VOLTA_PULO para trás, gira a\n"
  "        /// VEL_PED_PULO × CADENCIA_MAX e a mistura pedalar→pulo dura no mínimo T_MISTURA_PULO (prova11: Δjoelho 11°/q no pulo 1).</summary>\n"
  "        const float VOLTA_PULO = 0.9f * Mathf.PI, VEL_PED_PULO = 0.75f, T_MISTURA_PULO = 0.25f;\n"
  "        const float Q_INICIO_PULO = 7f, Q_AGACHA = 11f, QPS_CLIPE = 30f;", 1),
 ("                thetaPulo = theta + Mathf.Repeat(THETA_PULO - theta, 2f * Mathf.PI);          // pedais na horizontal, sem voltar o pedivela\n"
  "                tEntraPulo = Mathf.Max((Q_AGACHA - Q_INICIO_PULO) / QPS_CLIPE, (thetaPulo - theta) / CADENCIA_MAX);   // t02 13/11 rodada11: a mistura dura o caminho do pedivela",
  "                float frentePulo = Mathf.Repeat(THETA_PULO - theta, 2f * Mathf.PI);           // pedais na horizontal\n"
  "                thetaPulo = theta + (2f * Mathf.PI - frentePulo <= VOLTA_PULO ? frentePulo - 2f * Mathf.PI : frentePulo);   // t02 15/11 rodada12: horizontal logo atrás → o pedivela volta (era quase 1 volta para a frente)\n"
  "                tEntraPulo = Mathf.Max(T_MISTURA_PULO, Mathf.Abs(thetaPulo - theta) / (CADENCIA_MAX * VEL_PED_PULO));   // t02 15/11 rodada12: a mistura dura o caminho do pedivela, mín. 0,25 s (era 0,133 s)", 1),
 ("theta = Mathf.MoveTowards(theta, thetaPulo, (pulando ? CADENCIA_MAX : CADENCIA_MAX * 1.5f) * dt);",
  "theta = Mathf.MoveTowards(theta, thetaPulo, (pulando ? CADENCIA_MAX * VEL_PED_PULO : CADENCIA_MAX * 1.5f) * dt);   /* t02 15/11 rodada12: 0,75 × cadência máx. no pulo */", 1),
]
for a, b, n in T:
    c = s.count(a)
    if c != n: print("TRECHO MUDOU (%d x, esperado %d): %s" % (c, n, a[:80])); sys.exit(1)
    s = s.replace(a, b)
open(p, "w", encoding="utf-8-sig", newline="").write(s); print("ok")
