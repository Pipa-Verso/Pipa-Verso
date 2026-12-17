"""Item 04: SÓ LEITURA — a partir do .tsv do normais_celula.py, soma por OBJETO-FONTE (nome do pedaço sem _X_Z_N) a área de cima
e a virada para baixo. Piso INVERTIDO = mais de 50 % da área horizontal virada para baixo (sólido normal tem ~50 %: topo + fundo).
Uso: python invertidos.py <tsv> [saida]"""
import sys, re, collections
A = collections.defaultdict(lambda: [0.0, 0.0])
for l in open(sys.argv[1], encoding='utf-8').read().splitlines()[1:]:
    c = l.split('\t')
    if len(c) < 5 or c[0].endswith('_col.asset') or 'ERRO' in c[2]: continue
    nome = re.sub(r'_-?\d+_-?\d+_\d+\.asset$', '', c[0])[33:]
    A[nome][0] += float(c[2]); A[nome][1] += float(c[3])
inv = sorted(((v[1] / v[0], k, v[0], v[1]) for k, v in A.items() if v[0] > 1 and v[1] / v[0] > 0.55), reverse=True)
out = open(sys.argv[2], 'w', encoding='utf-8') if len(sys.argv) > 2 else sys.stdout
for f, k, a, b in inv: out.write('%5.0f%% virado | %9.0f m2 horizontais | %s\n' % (100 * f, a, k))
out.write('TOTAL objetos com piso invertido: %d\n' % len(inv))
