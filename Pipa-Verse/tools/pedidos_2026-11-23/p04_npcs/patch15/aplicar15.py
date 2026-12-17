# -*- coding: utf-8 -*-
"""P04 patch 15 (25/11): deslize do andar = velocidade do clipe × velocidade do agente. Sem trava de pé.
Medido na V5d (pe_quadro_antes.csv): o pé de apoio anda PARA A FRENTE no apoio (+4 a +31 cm) — o clipe cobre menos chão que o corpo;
o fator que zera varia por corpo (x1,18 Igor, x1,20 Caio, x1,43 Moço, x2,05 Morador 96): a natural fixa 0,910 × lossyScale.y não segue o
tamanho do corpo Genies (o passo de um clipe humanoide escala com Animator.humanScale, não com a escala do transform).
Correção: Personagem.VelocidadeNatural (Genies) = NAT_POR_HUMANSCALE × animator.humanScale. NAT_POR_HUMANSCALE sai do ajuste da fase
"antes" da V5e (coluna humanScale do pe_quadro: k = mediana(vel_raiz / (vel_clipe_necessaria) / humanScale) ... ver ajusta15.py).
Uso: python -I aplicar15.py <NAT_POR_HUMANSCALE>"""
import sys, os, re
ALVO = os.environ.get("P04_ALVO", "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Personagem.cs")
k = float(sys.argv[1]); assert 0.3 < k < 3.0, "constante fora do plausível"
s = open(ALVO, encoding="utf-8").read()
velho = "return vg * (animator != null ? animator.transform.lossyScale.y : 1f);"
assert s.count(velho) == 1, "âncora não encontrada (Personagem.cs mudou?)"
novo = ("// 25/11 P04 patch 15: o passo do clipe humanoide escala com humanScale (medido na V5d: fator 1,18–2,05 por corpo com lossyScale)\n"
        f"            return real == \"andar\" && animator != null && animator.isHuman ? {k:.4f}f * animator.humanScale : vg * (animator != null ? animator.transform.lossyScale.y : 1f);")
s = s.replace(velho, novo); open(ALVO, "w", encoding="utf-8").write(s); print("gravado", ALVO, "k =", k)
