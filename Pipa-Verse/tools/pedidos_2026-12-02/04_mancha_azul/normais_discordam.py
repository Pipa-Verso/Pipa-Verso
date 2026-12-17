"""Item 04: SÓ LEITURA — nas faces horizontais (|y geom| > 0,9), área em que a normal GUARDADA aponta ao contrário da face
(sinal de y diferente) = face que acende ao contrário (escura/azulada). Pula *_col.asset (colisão, sem visual).
Uso: python normais_discordam.py <entrada.tsv do normais_celula> <pasta> <saida.tsv>"""
import sys, os, numpy as np
sys.argv_ = sys.argv; sys.argv = ['x', os.devnull]
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'normais_celula.py'), encoding='utf-8').read().split('out = open')[0])
ent, pasta, said = sys.argv_[1:4]
nomes = sorted({l.split('\t')[0] for l in open(ent, encoding='utf-8').read().splitlines()[1:]
                if len(l.split('\t')) > 4 and (float(l.split('\t')[3]) > 0.5 or float(l.split('\t')[4]) > 0.5) and not l.split('\t')[0].endswith('_col.asset')})
o = open(said, 'w', encoding='utf-8'); tot = 0
for nm in nomes:
    P, N, C, T = ler(os.path.join(pasta, nm))
    for si, t in enumerate(T):
        if len(t) == 0 or N is None: continue
        a, b, c = P[t[:, 0]], P[t[:, 1]], P[t[:, 2]]
        g = np.cross(b - a, c - a); L = np.linalg.norm(g, axis=1); g = g / np.maximum(L[:, None], 1e-12)
        h = np.abs(g[:, 1]) > 0.9; ny = N[t].mean(1)[:, 1]
        ruim = h & (np.sign(ny) != np.sign(g[:, 1]))
        A = (L / 2)[ruim].sum()
        if A > 0.05: o.write('%s\t%d\t%.2f\n' % (nm, si, A)); tot += A
o.write('TOTAL\t-\t%.2f\n' % tot); o.close(); print('total m2 com normal ao contrário:', round(tot, 2))
