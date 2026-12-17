# Uma vez (25/11, 4ª): no posto não repete o teste de fio (o céu já foi aprovado pelo planejamento) e o prazo para chegar ao lugar
# cai de 40 s para 20 s (correndo a 4,5 m/s). Edita o aplicar12.py linha a linha.
import os
AQ = os.path.dirname(os.path.abspath(__file__)); f = os.path.join(AQ, "aplicar12.py")
L = open(f, encoding="utf-8").read().split("\n"); out = []; n1 = n2 = 0
for l in L:
    if "var alvoCeu = Demo.EspacoPipas.Alvo(ancoraCeu ?? hand" in l: n1 += 1; continue
    if "return !ObstaculosPipa.Toca(hand, alvoCeu, 2f, out _, out _);" in l:
        pre = l[:l.index('"')]
        out.append(pre + '"            // no posto (até 6 m) o céu já foi aprovado pelo planejamento (EspacoPipas.CeuLivre da mão do posto até o lugar, com folga):\\n"')
        out.append(pre + '"            // repetir aqui um teste de fio mais grosso fazia a criança voltar a andar sem fim (25/11, 4ª)\\n"')
        out.append(pre + '"            return true;\\n"'); n1 += 1; continue
    if "if (v.levandoT > 40f) ChegouAoLugar(v, true);" in l: l = l.replace("v.levandoT > 40f", "v.levandoT > 20f").replace("sem chegar em 40 s", "sem chegar em 20 s"); n2 += 1
    out.append(l)
assert n1 == 2 and n2 == 1, (n1, n2)
open(f, "w", encoding="utf-8").write("\n".join(out)); print("aplicar12: teste de fio no posto removido; prazo 20 s")
