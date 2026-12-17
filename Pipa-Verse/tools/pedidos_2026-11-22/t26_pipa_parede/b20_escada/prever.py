# -*- coding: utf-8 -*-
# T26 b20_escada: previsao FORA do Unity do que o script novo vai responder, com (1) os numeros que o b19 mediu DENTRO do Unity as
# 16:14 de 24/11 (rodada_b19_resultados/t26_escada_colisor_saida.txt: avanco, maior lado e topo da malha de cada escada desenhada),
# (2) o plano e (3) a conta do alcance da capsula do jogador. So leitura.   python prever.py
import os, io, re, json, math
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
PLANO = {e["id"]: e for e in json.load(io.open(os.path.join(RAIZ, "tools", "escadas_mao_plano.json"), encoding="utf-8-sig"))["escadas"]}
SAIDA = io.open(os.path.join(RAIZ, "tools", "pedidos_2026-11-22", "rodada_b19_resultados", "t26_escada_colisor_saida.txt"), encoding="utf-8").read()
SAPATA, MEIA_LATERAL, TOL, BASE, ABAIXO = 0.05, 0.025, 0.01, 0.25, 0.05
S = []
def L(s):
    print(s); S.append(s)
def f(x): return float(x.replace(",", "."))
rx = re.compile(r"/ (Casa_\S+_EscadaMao_(\d+)) .*topo da malha ([\d,]+) \(laje ([\d,]+)\), avanço ([\d,]+) m .*de lado ([\d,]+) m")
passa, rec = [], []
for m in rx.finditer(SAIDA):
    e = PLANO[int(m.group(2))]; topo, laje, frente, lado = f(m.group(3)), f(m.group(4)), f(m.group(5)), f(m.group(6))
    ok = abs(frente - (e["afasta"] + SAPATA)) <= TOL and abs(lado - (e["meia_largura"] + SAPATA)) <= TOL and abs(topo - e["topo"]) <= TOL
    (passa if ok else rec).append("%s (avanço %.3f, lado %.3f)" % (m.group(1), frente, lado))
L("1. Critério novo sobre as medidas do Unity das 16:14 (frente = afasta + 0,05; lado = meia_largura + 0,05; topo = laje; folga 1 cm):")
L("   escadas lidas %d; PASSAM %d; RECUSADAS %d:" % (len(passa) + len(rec), len(passa), len(rec)))
for r in rec: L("      " + r)
L("   (são as MESMAS 3 medidas que decidem no script novo; o recuo até a parede e o outro lado só saem impressos)")
e = PLANO[4027]; pt = (-13.20, 6.34, 4.96)
av = (pt[0] - e["px"]) * e["nx"] + (pt[2] - e["pz"]) * e["nz"]; la = abs((pt[0] - e["px"]) * e["nz"] - (pt[2] - e["pz"]) * e["nx"])
prof = e["afasta"] - MEIA_LATERAL; y0, y1 = e["chao"] + BASE, e["topo"] - ABAIXO
L("2. Ponto onde o laço entrou 11 mm (cq12_modo1_log.txt:50, pt=(-13,20; 6,34; 4,96)) x caixa nova da 4027:")
L("   avanço da parede %.3f m (caixa 0,000…%.3f) | de lado %.3f m (caixa %.3f…%.3f) | altura %.2f (caixa %.2f…%.2f) -> %s" % (
    av, prof, la, e["meia_largura"] - MEIA_LATERAL, e["meia_largura"] + MEIA_LATERAL, pt[1], y0, y1,
    "DENTRO da caixa" if 0 <= av <= prof and abs(la - e["meia_largura"]) <= MEIA_LATERAL and y0 <= pt[1] <= y1 else "FORA"))
L("3. Mãos-francesas do gerador (escadas_mao_blender.py:80-83) x altura da caixa, nas %d escadas:" % len(PLANO))
pb, pt_ = 9, 9
for e in PLANO.values():
    hs = [e["chao"] + 0.35 + k * 1.5 for k in range(int((e["topo"] - e["chao"] - 0.6) / 1.5) + 1)] + [e["topo"] - 0.12]
    pb = min(pb, min(hs) - 0.035 - (e["chao"] + BASE)); pt_ = min(pt_, (e["topo"] - ABAIXO) - (max(hs) + 0.035))
L("   menor sobra embaixo da chapa mais baixa %.3f m; menor sobra acima da chapa mais alta %.3f m (>= 0 = todas cobertas na altura)" % (pb, pt_))
L("   de lado: tubo da mão-francesa ±0,012 m dentro de ±0,025 da caixa; a chapa da parede (±0,035, 8 mm de espessura) sobra 1 cm de cada lado")
L("4. A cápsula do jogador alcança a caixa? (Jogador.cs:46 RAIO 0,32; :543 skinWidth 0,02; caixas \"lateral\" 0,05 em afasta 0,18, meia_largura 0,22)")
ml, af = 0.22, 0.18; cx, cy = ml - MEIA_LATERAL, af + MEIA_LATERAL    # quina de dentro/da frente da caixa "lateral"
for r in (0.32, 0.34):
    centro = cy + math.sqrt(r * r - cx * cx); frente = centro - r
    d = math.hypot(cx, centro - (af - MEIA_LATERAL))
    L("   raio %.2f: encostada nas duas laterais o centro fica a %.3f m da parede e a frente dela a %.3f m; distância do centro à quina da caixa nova %.3f m (> raio: folga %.1f cm)" % (r, centro, frente, d, (d - r) * 100))
    L("             uma caixa ÚNICA na largura da escada até %.3f m seria tocada (%.1f cm para dentro dela); os degraus (frente em 0,195) %.1f cm" % (af - MEIA_LATERAL, (af - MEIA_LATERAL - frente) * 100, (0.195 - frente) * 100))
io.open(os.path.join(AQUI, "prever.txt"), "w", encoding="utf-8").write("\n".join(S) + "\n")
