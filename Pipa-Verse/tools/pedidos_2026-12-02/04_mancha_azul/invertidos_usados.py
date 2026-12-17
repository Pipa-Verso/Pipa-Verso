"""Item 04: SÓ LEITURA — dos pedaços de PisosCelula, só os que as cenas do jogo (núcleo Gerado/Cidade/ReeloCity.unity + setores)
REALMENTE usam; soma por objeto-fonte a área horizontal e a virada para baixo (do .tsv do normais_celula.py).
Uso: python invertidos_usados.py <raiz Assets> <pasta PisosCelula> <pasta cenas Gerado/Cidade> <tsv> <saida>"""
import sys, os, re, glob, collections
raiz, pasta, cenas, tsv, said = sys.argv[1:6]
g2f = {}
for m in glob.glob(os.path.join(pasta, '*.asset.meta')):
    with open(m, encoding='utf-8', errors='replace') as f:
        for l in f:
            if l.startswith('guid:'): g2f[l.split()[1]] = os.path.basename(m[:-5]); break
usados = collections.Counter()
for c in [os.path.join(cenas, 'ReeloCity.unity')] + glob.glob(os.path.join(cenas, 'Setores', '*.unity')):
    for g in re.findall(r'm_Mesh: \{fileID: \d+, guid: (\w+)', open(c, encoding='utf-8', errors='replace').read()):
        if g in g2f: usados[g2f[g]] += 1
A = collections.defaultdict(lambda: [0.0, 0.0, 0])
for l in open(tsv, encoding='utf-8').read().splitlines()[1:]:
    c = l.split('\t')
    if len(c) < 5 or c[0] not in usados or c[0].endswith('_col.asset'): continue
    k = re.sub(r'_-?\d+_-?\d+_\d+\.asset$', '', c[0])[33:]
    A[k][0] += float(c[2]); A[k][1] += float(c[3]); A[k][2] += 1
o = open(said, 'w', encoding='utf-8'); n = 0
for k, (a, b, q) in sorted(A.items(), key=lambda x: -x[1][1] / max(x[1][0], 1e-9)):
    if a > 1 and b / a > 0.55: o.write('%5.0f%% virado | %9.0f m2 | %d pedaços usados | %s\n' % (100 * b / a, a, q, k)); n += 1
o.write('TOTAL objetos com piso invertido EM USO: %d (de %d pedaços de piso usados)\n' % (n, len(usados))); o.close()
