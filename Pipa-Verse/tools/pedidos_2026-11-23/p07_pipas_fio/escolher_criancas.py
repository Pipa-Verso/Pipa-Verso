# P04_PELE_BRACO_4: escolhe 2 crianças de cada corpo base no corpos.txt do p07_corpos ("nome|corpo|estado|dist|naMalha=..|doPosto=..").
# Só quem está VOANDO, com o corpo MONTADO e a ≤ 45 m do jogador (o jogador já está na Pracinha). Escreve 1 nome por linha (UTF-8).
# Corpo "_menina" e "_menina_recorte" são o mesmo corpo base. Se não fechar 2+2, escreve o que achou (o roteiro aborta com < 4).
import sys, collections
L = []
for l in open(sys.argv[1], encoding="utf-8"):
    c = l.rstrip("\r\n").split("|")
    if len(c) < 4 or c[1].startswith("("): continue
    try: d = float(c[3])
    except ValueError: continue
    if c[2] == "Voando" and 0 <= d <= 45: L.append((c[0], c[1].replace("_recorte", ""), d))
L.sort(key=lambda x: x[2])
por = collections.OrderedDict()
for n, corpo, d in L:
    por.setdefault(corpo, [])
    if len(por[corpo]) < 2: por[corpo].append(n)
for corpo in por:
    if len(por[corpo]) == 2:
        for n in por[corpo]: print(n)
