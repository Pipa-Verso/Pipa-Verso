# t02 rodada13 (15/11) — patch por TRECHO ÚNICO. Uso: python patch13.py <Pedalar.cs> <Jogador.cs>
# Prova12 (19:33): Δjoelho 6/6 OK, mas PULO A mão×manopla varia 87 mm (≤ 8). Causa (play_prova12.txt quadro a quadro): na mistura
# pedalar→pulo a pose do PEDALAR ficava no referencial do CHÃO (noChao, basePulo), mas do q11,5 em diante a bike arfa e sobe
# (bmx_bunnyhop_bike.json: pitch q12 3,5° → q15 20°, frente +0,30 m). As mãos do pedalar ficam onde a manopla estava com a bike no chão:
# pulso×manopla 125 → 26 mm no pulo A (mistura 0,365 s, ainda 40% de pedalar na decolagem) e 125 → 39 mm no pulo 1 da rodada11
# (mistura 0,51 s: 62 mm). O pulo que ganha a mistura mais longa é o que estoura — não é o IK (o GuidaoBike só soma o esterço).
# Correção: o pedalar da mistura vai no referencial da BIKE (posição/rotação dela neste quadro), como ele é aplicado pedalando
# (pose e bike em noChao/rotPedal). Sem arfagem (q < 12) é idêntico ao de hoje; joelho simulado igual (simular13.py: 6,1/6,9°/q).
import re, sys
pp, pj = sys.argv[1], sys.argv[2]
sp = open(pp, encoding="utf-8-sig", newline="").read(); sj = open(pj, encoding="utf-8-sig", newline="").read()
if "rodada13" in sp and "rodada13" in sj: print("JA_APLICADO"); sys.exit(0)
if "rodada12" not in sp: print("NAO: o Pedalar.cs não tem a rodada12"); sys.exit(1)
a = "if (entP < 1f) j.PoseCenaTransicao(PULO, qP, noChao, basePulo, ped, qPed, 1f - entP);"
b = ("if (entP < 1f) j.PoseCenaTransicao(PULO, qP, noChao, basePulo, ped, qPed, 1f - entP, bike.transform.position, bike.transform.rotation);"
     "   // t02 15/11 rodada13: o pedalar da mistura vai com a bike (arfagem do pulo); no chão as mãos dele ficavam 100 mm fora da manopla")
if "rodada13" not in sp:
    if sp.count(a) != 1: print("TRECHO MUDOU (Pedalar.cs, %d x)" % sp.count(a)); sys.exit(1)
    sp = sp.replace(a, b)
if "rodada13" not in sj:
    rx = re.compile(r"(            PoseOrigem2 = origem; PoseRot2 = rot; PoseMistura = pesoAnterior;(\r?\n)        \}\2)")
    m = rx.findall(sj)
    if len(m) != 1: print("TRECHO MUDOU (Jogador.cs, %d x)" % len(m)); sys.exit(1)
    nl = m[0][1]
    novo = nl.join([
        "        /// <summary>t02 15/11 rodada13: igual, com a anterior no PRÓPRIO referencial (ex.: pedalar → bunny hop: o pedalar vai com a",
        "        /// bike que arfa e sobe, as mãos na manopla e os pés nos pedais).</summary>",
        "        public void PoseCenaTransicao(string clipe, float quadro, Vector3 origem, Quaternion rot, string anterior, float quadroAnterior, float pesoAnterior, Vector3 origemAnterior, Quaternion rotAnterior)",
        "        {",
        "            PoseCenaTransicao(clipe, quadro, origem, rot, anterior, quadroAnterior, pesoAnterior);",
        "            if (PoseTransicao) { PoseOrigem2 = origemAnterior; PoseRot2 = rotAnterior; }",
        "        }", ""])
    sj = rx.sub(lambda mm: mm.group(1) + novo, sj, count=1)
open(pp, "w", encoding="utf-8-sig", newline="").write(sp); open(pj, "w", encoding="utf-8-sig", newline="").write(sj); print("ok")
