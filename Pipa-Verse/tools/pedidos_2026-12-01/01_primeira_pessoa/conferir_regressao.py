# -*- coding: utf-8 -*-
"""02/12/2026 (lote 01/12, item 1): conferência de regressão POR CÓDIGO (sem Play).

Garante, lendo os .cs em Assets, que:
  1. o empinar em 1ª pessoa fica idêntico: braços da corrida zerados no ramo da pipa (ZerarCorrida), peso da corrida só sem
     pipa na mão, balanço da câmera desligado com a pipa no ar (seguindoPipaFP) e com a pipa na mão;
  2. os limites da lei continuam no caminho dos braços da corrida (Braco → cotovelo 5…140, LimitarPunho ±70/±25,
     RepartirTorcao ≤ 36° nos dois braços);
  3. o corpo vira com a câmera só em 1ª pessoa, fora da pipa, fora de bike/skate/nado/escada/planador;
  4. os números do inspector batem com os da conta (conta_bracos_corrida.py).
Uso: python conferir_regressao.py   (sai com 0 = passa)
"""
import io, re, sys

import os
# pasta dos .cs (padrão: Assets; um argumento confere outra pasta, ex. a cópia novo/ antes de aplicar)
S = sys.argv[1] if len(sys.argv) > 1 else r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"


def ler(n): return io.open(os.path.join(S, n), encoding="utf-8-sig").read()


falhas = []
def conf(cond, msg):
    print(("ok    " if cond else "FALHA ") + msg)
    if not cond: falhas.append(msg)


maos, car, cam, jogo, jp, aj = (ler(n) for n in ("MaosPipaPrimeiraPessoa.cs", "CarretelNaMao.cs", "CameraRig.cs", "Jogo.cs",
                                                  "JogoPipaJogabilidade.cs", "AjustesPipaJogador.cs"))
# 1. empinar intacto
ramo = car[car.index("if (recolhendo)\n") if "if (recolhendo)\n" in car else car.index("if (recolhendo)"):car.index("// puxador no punho")]
conf("maosFP.ZerarCorrida()" in ramo and ramo.index("maosFP.ZerarCorrida()") < ramo.index("CarretelEMaosDoJogador"),
     "ramo da pipa zera os braços da corrida antes das mãos do empinar")
conf(car.index("maosFP.AplicarCorrida(") > car.index("pipaJogador.ColarNaMao(pontaPunho);") and car.count("maosFP.AplicarCorrida(") == 1,
     "AplicarCorrida só depois do ramo da pipa (que termina em return)")
conf(re.search(r"bool fp = rig\.primeiraPessoa && !naMao", jp) is not None, "peso da corrida e balanço só sem pipa na mão")
conf(re.search(r"bool bal = balancoFP && !seguindoPipaFP;", cam) is not None and "if (!bal) { rolAtual = 0f; pousoAtual = 0f; }" in cam,
     "balanço da câmera desligado com a pipa no ar (rolagem e pouso zerados na hora)")
conf("public bool Aplicar(Animator an, Transform corpo, Camera cam, Vector3 pipa, AjustesPipaJogador aj, bool ativo," in maos,
     "assinatura do Aplicar do empinar inalterada")
conf(maos.count("peito, aj, cum, cr, Peso, 1f)") == 3, "as 3 chamadas do empinar passam Peso e folga inteira (comportamento de antes)")
# 2. limites da lei
corr = maos[maos.index("public bool AplicarCorrida("):maos.index("public string FolgaBracoTronco()")]
conf("Braco(an, direito, alvo, Vector3.zero" in corr, "corrida usa o mesmo Braco (dobradiça do clipe, punho do clipe)")
conf("RepartirTorcao(an, true, ref torD, sb);" in corr and "RepartirTorcao(an, false, ref torE, sb);" in corr, "torção repartida nos dois braços")
conf("COTOVELO_MIN = 5f, COTOVELO_MAX = 140f, PUNHO_FLEX = 70f, PUNHO_DESVIO = 25f" in maos and "TWIST_MAX = 36f" in maos,
     "constantes dentro da lei (cotovelo 0…145, punho ±80/±30, Twist ≤ 36)")
braco = maos[maos.index("bool Braco(Animator an"):maos.index("public static void LimitarPunho(")]
conf("Mathf.Clamp(180f - Mathf.Acos(cosI) * Mathf.Rad2Deg, COTOVELO_MIN, COTOVELO_MAX)" in braco and braco.count("LimitarPunho(B, C, medio, indic, mind);") == 2,
     "Braco prende cotovelo e punho (também depois da mistura de peso)")
# 3. corpo com a câmera
m = re.search(r"if \(rig\.primeiraPessoa && tela == TelaDemo\.Jogo && cenaLoja == null && !jogador\.Nadando && !jogador\.EscadaCalculada\s*"
              r"&& !\(pedalar != null && pedalar\.Ativo\) && !\(skate != null && skate\.Ativo\) && !\(planador != null && planador\.Ativo\)\)\s*"
              r"intent\.faceYaw = Tri\.YawDe\(rig\.Frente\(\)\);", jogo)
conf(m is not None, "corpo vira com a câmera só em 1ª pessoa a pé")
bloco = jogo[jogo.index("if (!empinando)"):jogo.index("else if (pipa.Active && pipa.state != EstadoPipa.Recolhendo)")]
conf(m is not None and m.start() > jogo.index("if (!empinando)") and "intent.faceYaw = Tri.YawDe(rig.Frente());" in bloco,
     "dentro do ramo sem pipa (empinando continua virando para a pipa/movimento como antes)")
# 4. números
v = re.search(r"maoCorridaTela = new Vector3\(([-\d.]+)f, ([-\d.]+)f, ([-\d.]+)f\)", aj)
conta = io.open(r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-12-01\01_primeira_pessoa\conta_bracos_corrida.py", encoding="utf-8").read()
t = re.search(r"TELA = \(([-\d.]+), ([-\d.]+), ([-\d.]+)\)", conta)
conf(v is not None and t is not None and tuple(map(float, v.groups())) == tuple(map(float, t.groups())), "maoCorridaTela = o alvo conferido na conta")
p = re.search(r"pitchMaosCorrida = ([\d.]+)f", aj); lp = re.search(r"LIM_PITCH = ([\d.]+)", conta)
conf(p is not None and lp is not None and float(p.group(1)) == float(lp.group(1)), "pitchMaosCorrida = o da conta")
print("RESULTADO:", "PASSA" if not falhas else f"FALHA ({len(falhas)})")
sys.exit(0 if not falhas else 1)
