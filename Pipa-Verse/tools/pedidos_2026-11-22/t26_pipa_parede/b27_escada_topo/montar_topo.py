# -*- coding: utf-8 -*-
# T26 b27 (25/11/2026) — gera os scripts da VARIANTE "TOPO INTEIRO" a partir dos do b26_escada (que NÃO são editados):
#   t26_escada_topo.cs (lista) / _aplicar.cs / _desfazer.cs   = b26_escada/t26_escada_colisor.cs com: topo das caixas em laje - 0,05
#        (era laje - 0,60), o componente PipaVerse.Mundo.IgnorarJogador em cada caixa, saídas em rodada_b27_resultados/.
#        O _desfazer é o mesmo do b26 (tira TODO filho "T26_ColisorEscada": serve para as caixas do b26 e para as desta variante).
#        _aplicar SÓ compila com o IgnorarJogador.cs em Assets (aplicar_ignorar.py --aplicar antes, com o Unity fechado).
#   t26_escada_subida.cs   = b26_escada/t26_escada_subida.cs com a regra da variante: se as caixas carregadas têm IgnorarJogador,
#        folga negativa é aceita SÓ com o controlador desligado e SÓ se o par jogador x caixa está em Physics.IgnoreCollision
#        (conferido em toda amostra com o controlador ligado); com o controlador LIGADO continua exigindo folga >= 2 cm.
#        Sem o componente nas caixas (desenho do b26) a regra é a do b26, igual.
#   comparar.py            = cópia igual do b26 (usado pelo comparar_topo.py).
#   python montar_topo.py
import os, io, sys, shutil
AQUI = os.path.dirname(os.path.abspath(__file__)); B26 = os.path.join(os.path.dirname(AQUI), "b26_escada")


def troca(t, a, b, vezes=1):
    n = t.count(a)
    if n != vezes: print("FALHA: âncora aparece %d vez(es), esperado %d: %s" % (n, vezes, a[:90])); sys.exit(1)
    return t.replace(a, b)


def gravar(nome, t):
    io.open(os.path.join(AQUI, nome), "w", encoding="utf-8", newline="\n").write(t); print("gerado " + nome)


# ---------------------------------------------------------------- caixas até laje - 0,05 + IgnorarJogador
t = io.open(os.path.join(B26, "t26_escada_colisor.cs"), encoding="utf-8").read().lstrip("﻿")
t = troca(t, "TOL = 0.01f, BASE = 0.25f, ABAIXO_DA_LAJE = 0.60f;", "TOL = 0.01f, BASE = 0.25f, ABAIXO_DA_LAJE = 0.05f;   // b27 TOPO INTEIRO: de volta a 0,05 (cobre todas as mãos-francesas); o jogador ignora as caixas (IgnorarJogador) //")
t = t.replace("rodada_b26_resultados", "rodada_b27_resultados")
t = troca(t, "    go.AddComponent<BoxCollider>().size = new Vector3(2f * MEIA_LATERAL, y1 - y0, prof) / k;\n",
          "    go.AddComponent<BoxCollider>().size = new Vector3(2f * MEIA_LATERAL, y1 - y0, prof) / k;\n"
          "    go.AddComponent<PipaVerse.Mundo.IgnorarJogador>();   // b27 TOPO INTEIRO: o CharacterController do jogador não colide com esta caixa\n")
CAB = ("// 25/11/2026 T26 b27 — VARIANTE \"TOPO INTEIRO\" (gerado por b27_escada_topo/montar_topo.py a partir de b26_escada/t26_escada_colisor.cs):\n"
       "// caixas até LAJE - 0,05 (o b26 parava em laje - 0,60) + componente PipaVerse.Mundo.IgnorarJogador em cada caixa. Exige o\n"
       "// IgnorarJogador.cs em Assets (aplicar_ignorar.py). Saídas em rodada_b27_resultados/. NÃO É O DESENHO APROVADO: pronta, separada.\n")
MODO = 'const string MODO = "%s";'
base_modo = [m for m in ("conferir", "aplicar", "desfazer") if t.count(MODO % m) == 1]
if len(base_modo) != 1: print("FALHA: não achei a constante MODO"); sys.exit(1)
for modo, nome in (("conferir", "t26_escada_topo.cs"), ("aplicar", "t26_escada_topo_aplicar.cs"), ("desfazer", "t26_escada_topo_desfazer.cs")):
    gravar(nome, CAB + t.replace(MODO % base_modo[0], MODO % modo))

# ---------------------------------------------------------------- teste de subida com a regra da variante
s = io.open(os.path.join(B26, "t26_escada_subida.cs"), encoding="utf-8").read().lstrip("﻿")
s = s.replace("t26_pipa_parede/b26_escada/", "t26_pipa_parede/b27_escada_topo/")
s = troca(s, "  const float FOLGA_MIN = 0.02f;\n",
          "  const float FOLGA_MIN = 0.02f;\n"
          "  /// <summary>b27: pares jogador x caixa conferidos com o controlador ligado; quantos sem Physics.IgnoreCollision; maior sequência de amostras sem.</summary>\n"
          "  static int paresVistos, paresSemIgnorar, semIgnorarSeguidos, semIgnorarMax;\n"
          "  /// <summary>b27: variante \"topo inteiro\" = alguma caixa carregada tem o componente IgnorarJogador (pelo nome: o teste compila sem ele em Assets).</summary>\n"
          "  static bool Variante() { foreach (var b in caixas) if (b != null && b.GetComponent(\"IgnorarJogador\") != null) return true; return false; }\n")
s = troca(s, "    if (cc.enabled && d < distLigado) distLigado = d;\n",
          "    if (cc.enabled && d < distLigado) distLigado = d;\n"
          "    if (cc.enabled && Variante()) {   // b27: o par jogador x caixa tem de estar ignorado sempre que o controlador está ligado\n"
          "      bool falta = false; foreach (var b in caixas) { if (b == null || !b.enabled || !b.gameObject.activeInHierarchy) continue; paresVistos++; if (!Physics.GetIgnoreCollision(cc, b)) { paresSemIgnorar++; falta = true; } }\n"
          "      semIgnorarSeguidos = falta ? semIgnorarSeguidos + 1 : 0; if (semIgnorarSeguidos > semIgnorarMax) semIgnorarMax = semIgnorarSeguidos;\n"
          "    }\n")
s = troca(s, "dist = distLigado = float.PositiveInfinity;", "dist = distLigado = float.PositiveInfinity; paresVistos = paresSemIgnorar = semIgnorarSeguidos = semIgnorarMax = 0;")
s = troca(s, "    bool tocou = caixas.Count > 0 && dist < FOLGA_MIN;   // b26: exige 2 cm de folga do volume da cápsula em todo o trajeto\n",
          "    bool vr = Variante();\n"
          "    // b26: exige 2 cm de folga do volume da cápsula em todo o trajeto.  b27 (variante topo inteiro, caixas com IgnorarJogador): folga\n"
          "    // negativa SÓ com o controlador desligado e SÓ com o par jogador x caixa em IgnoreCollision; com o controlador LIGADO, 2 cm.\n"
          "    // 1 ou 2 amostras seguidas sem o par (o quadro em que o controlador liga, antes do LateUpdate do componente) não reprovam; 3 ou mais, sim.\n"
          "    bool tocou = caixas.Count > 0 && (vr ? (distLigado < FOLGA_MIN || paresVistos == 0 || semIgnorarMax >= 3) : dist < FOLGA_MIN);\n"
          "    if (vr) nota += $\" VARIANTE TOPO INTEIRO (caixas com IgnorarJogador): folga negativa aceita só com o controlador desligado; pares jogador x caixa conferidos com o controlador ligado {paresVistos}, sem IgnoreCollision {paresSemIgnorar} (maior sequência {semIgnorarMax} amostras; reprova com 3 ou mais ou sem nenhum par conferido); com o controlador LIGADO exigido >= {N(FOLGA_MIN)};\";\n")
s = ("// 25/11/2026 T26 b27 — gerado por b27_escada_topo/montar_topo.py a partir de b26_escada/t26_escada_subida.cs: + regra da VARIANTE\n"
     "// \"TOPO INTEIRO\" (só vale quando as caixas carregadas têm o componente IgnorarJogador; sem ele o critério é o do b26, igual).\n") + s
gravar("t26_escada_subida.cs", s)
shutil.copyfile(os.path.join(B26, "comparar.py"), os.path.join(AQUI, "comparar.py")); print("copiado comparar.py (igual ao do b26)")
