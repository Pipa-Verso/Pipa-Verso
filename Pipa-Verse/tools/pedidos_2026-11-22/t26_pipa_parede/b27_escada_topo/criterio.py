# -*- coding: utf-8 -*-
# T26 b27: CRITÉRIO DA PROVA DA RABIOLA NA ESCADA, lido do log do teste (medidas/<rodada>_log.txt).
#   PASSA      = o teste terminou (RESUMO), mediu o caso w1_V-45 e NENHUMA linha de penetração ("bateu ...") cita a escada, nem no
#                COLISOR do jogo (T26_ColisorEscada / colisor filho da escada) nem na MALHA DESENHADA (vis:.../Casa_*_EscadaMao_<id>).
#   NÃO PASSA  = há penetração na escada: diz o caso, quantos mm, se foi colisor ou malha desenhada, e o ponto.
#   SEM PROVA  = o teste não terminou / não começou / não mediu o w1_V-45.
# Os casos mirados (e<id>_...) entram na mesma regra; além disso mostra a que distância a pipa de cada um chegou do alvo: um mirado
# que não chegou a 0,5 m da mão-francesa não prova nada sozinho (dito na saída), mas não reprova.
#   python criterio.py LOG [id da escada, padrão 4027] [--mirado]      saída 0 = PASSA, 1 = NÃO PASSA, 2 = SEM PROVA
import sys, io, re
arg = [a for a in sys.argv[1:] if not a.startswith("--")]; MIRADO = "--mirado" in sys.argv
if not arg: print("uso: criterio.py LOG [id] [--mirado]"); sys.exit(2)
ID = arg[1] if len(arg) > 1 else "4027"
try: linhas = io.open(arg[0], encoding="utf-8", errors="replace").read().splitlines()
except IOError: print("SEM PROVA: não existe o log %s" % arg[0]); sys.exit(2)
RX_CASO = re.compile(r"\b(w\d+_[A-Za-z0-9-]+|e\d+_[A-Za-z]+|jogador)\b")
fim = {}       # caso -> (colisor: corpo, cauda, linha ; malha desenhada: corpo, cauda)
for l in linhas:
    m = re.match(r"\s{2}(\S+): .*?fim corpo (\d+) / cauda (\d+) / linha (\d+) mm; contra a malha desenhada[^:]*: corpo (\d+) / cauda (\d+) mm", l)
    if m: fim[m.group(1)] = tuple(int(x) for x in m.groups()[1:])
batidas = []; outras = 0
for l in linhas:
    if "bateu" not in l: continue
    na_escada = ("EscadaMao_" + ID) in l
    if not na_escada:
        if "T26_ColisorEscada" in l or "EscadaMao_" in l: outras += 1
        continue
    c = RX_CASO.search(l); caso = c.group(1) if c else "?"
    mm = re.search(r"(\d+) mm", l); onde = "MALHA DESENHADA" if "vis:" in l else "COLISOR"
    if mm: v = int(mm.group(1))
    elif caso in fim: v = max(fim[caso][0:3]) if onde == "COLISOR" else max(fim[caso][3:5])
    else: v = -1
    pt = re.search(r"pt=\(([^)]*)\)", l)
    batidas.append((caso, onde, v, pt.group(1) if pt else "?", l.strip()[:260]))
mirados = [l.strip() for l in linhas if "b27 mirado" in l]
medidos_w1 = sorted(k for k in fim if k.startswith("w1_")); medidos_e = sorted(k for k in fim if k.startswith("e" + ID + "_"))
print("log %s: %d linhas; casos medidos: %d (parede w1: %d; mirados na escada %s: %d)" % (arg[0], len(linhas), len(fim), len(medidos_w1), ID, len(medidos_e)))
for k in medidos_w1 + medidos_e:
    f = fim[k]; print("  %-14s colisor: corpo %d / cauda %d / linha %d mm | malha desenhada: corpo %d / cauda %d mm" % ((k,) + f))
perto = 0
for l in mirados:
    print("  " + l[:300]); m = re.search(r"chegou a (\d+) mm do alvo", l)
    if m and int(m.group(1)) <= 500: perto += 1
if outras: print("  (fora do critério: %d linha(s) de penetração em OUTRA escada de mão)" % outras)
sem = []
if not any(l.startswith("RESUMO") for l in linhas): sem.append("o teste não chegou ao RESUMO")
if any("TESTE NÃO INICIADO" in l for l in linhas): sem.append("TESTE NÃO INICIADO")
if "w1_V-45" not in fim: sem.append("o caso w1_V-45 não foi medido")
if MIRADO and len(medidos_e) < 4: sem.append("só %d dos 4 casos mirados foram medidos" % len(medidos_e))
if batidas:
    print("CRITÉRIO b27: NÃO PASSA — a pipa/rabiola entrou na escada %s em %d medida(s):" % (ID, len(batidas)))
    for caso, onde, v, pt, l in batidas: print("  %s: %s mm — %s, ponto (%s) | %s" % (caso, v if v >= 0 else "?", onde, pt, l))
    sys.exit(1)
if sem: print("CRITÉRIO b27: SEM PROVA — " + "; ".join(sem)); sys.exit(2)
print("CRITÉRIO b27: PASSA — 0 mm no colisor e 0 mm na malha desenhada da escada %s em %d casos (w1_V-45 incluído%s)" % (ID, len(medidos_w1) + len(medidos_e), "; %d de %d mirados chegaram a 0,5 m da mão-francesa" % (perto, len(medidos_e)) if medidos_e else "; sem casos mirados"))
if medidos_e and perto == 0: print("  ATENÇÃO: nenhum caso mirado chegou a 0,5 m da mão-francesa: a prova é só a da parede w1 (ver as fotos).")
sys.exit(0)
