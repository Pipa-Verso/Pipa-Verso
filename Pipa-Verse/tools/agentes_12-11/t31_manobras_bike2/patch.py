# t31: edições pontuais no Pedalar.cs do disco (relido na hora). Cada âncora antiga tem de aparecer 1 vez; senão não grava nada.
import sys
alvo = sys.argv[1]; s = open(alvo, encoding='utf-8', newline='').read()
if 'retomaV' in s: print('ja aplicado'); sys.exit(0)
P = [
("        const float MISTURA_MAN = 6f, VEL_FAKIE = 2f;\n",
 "        const float MISTURA_MAN = 6f, VEL_FAKIE = 2f;\n"
 "        /// <summary>12/11/2026 (t31): saindo de ré de uma manobra (180, fakie) com W: m/s² até voltar para a frente; a velocidade a retomar.</summary>\n"
 "        const float REVERTE_MANOBRA = 25f; float retomaV;\n"),
("            if (!Ativo || fase != Fase.Andando || man != null || quadril == null) return;\n            guidaoBike.MaosNasManoplas(quadril.GetComponentInParent<Animator>());\n        }\n",
 "            if (!Ativo || fase != Fase.Andando || (man != null && !SemPecasNoClipe) || quadril == null) return;\n            guidaoBike.MaosNasManoplas(quadril.GetComponentInParent<Animator>());\n        }\n\n"
 "        /// <summary>12/11/2026 (t31): manobra em andamento cujo clipe não mexe no guidão (só esses usam o esterço do jogo na entrada).</summary>\n"
 "        bool SemPecasNoClipe => man != null && (man.nomesPecas == null || man.nomesPecas.Length == 0);\n"),
("                if (man.id == \"track_stand\" || man.id == \"endo\") v = Mathf.MoveTowards(vAntes, 0f, freia * dt);\n                else if (man.id == \"fakie\")",
 "                // 12/11/2026 (t31, \"todas as manobras têm que dar pra fazer andando\"): track stand e endo freavam até parar\n"
 "                // (freia·dt → 0 m/s); agora o track stand perde devagar como os outros laços e o endo segue na velocidade da entrada\n"
 "                if (man.id == \"fakie\")"),
("                else v = vAntes;                                                          // de uma vez: a velocidade da entrada\n            }\n",
 "                else v = vAntes;                                                          // de uma vez: a velocidade da entrada\n            }\n"
 "            // 12/11/2026 (t31, Eduardo: \"fiz, ele caiu no chão... estou apertando para ir para frente e não para trás, está muito\n"
 "            // demorado\"): saiu da manobra andando de ré (o 180 aterrissa em fakie; o fakie) e W apertado → vai para a frente NA HORA\n"
 "            // (REVERTE_MANOBRA m/s²: ~0,2 s de ré) até a velocidade que tinha — era a arrancada de 3 m/s² a partir da ré (~3 s).\n"
 "            if (retomaV > 0f && man == null && !pulando)\n            {\n"
 "                float vAlvo = Mathf.Min(retomaV, alvo);\n"
 "                if (frCru > 0.1f && !descendo) { v = Mathf.MoveTowards(vAntes, vAlvo, REVERTE_MANOBRA * dt); if (v >= vAlvo - 0.01f) retomaV = 0f; }\n"
 "                else if (v >= -0.05f) retomaV = 0f;\n            }\n"),
("            else { fr = 0f; ld = 0f; }\n",
 "            // 12/11/2026 (t31, Eduardo: \"tem que dar pra guiar mesmo fazendo a manobra... não pode ser como uma cena que corta o\n"
 "            // controle\"): a de uma vez não pedala (segue na velocidade da entrada) mas VIRA, como no pulo (aj.giroNoAr) — era ld = 0\n"
 "            else { fr = 0f; ld *= aj.giroNoAr; }\n"),
("            if (virou) { yaw = Tri.YawDe(frente1.normalized); if (Vector3.Dot(frente0, frente1) < 0f) v = -v; }   // mesma direção no mundo\n",
 "            if (virou) { yaw = Tri.YawDe(frente1.normalized); if (Vector3.Dot(frente0, frente1) < 0f) v = -v; }   // mesma direção no mundo\n"
 "            retomaV = v < -0.05f ? -v : 0f;                     // 12/11 (t31): de ré na saída → W volta para a frente na hora\n"),
("                bike.Girar(thM, roda);\n                man.Pecas(qM, bike);\n",
 "                bike.Girar(thM, roda);\n"
 "                // 12/11/2026 (t31): o guidão esterçado da entrada volta a reto junto com a entrada do clipe (as mãos do clipe são\n"
 "                // do guidão reto; antes o guidão ficava parado no ângulo da curva e as mãos fora das manoplas)\n"
 "                if (SemPecasNoClipe) guidaoBike.Aplicar(guidao * Mathf.Lerp(aj.guidaoVisualMax, aj.guidaoVisualMin, Mathf.Clamp01(Mathf.Abs(v) / Mathf.Max(0.1f, velRapida))) * (1f - se));\n"
 "                man.Pecas(qM, bike);\n"),
]
crlf = '\r\n' in s
if crlf: s = s.replace('\r\n', '\n')
for old, new in P:
    n = s.count(old)
    if n != 1: print('TRECHO NAO BATE (%d vezes):\n%s' % (n, old)); sys.exit(2)
for old, new in P: s = s.replace(old, new, 1)
if crlf: s = s.replace('\n', '\r\n')
open(alvo, 'w', encoding='utf-8', newline='').write(s); print('aplicado %d trechos' % len(P))
