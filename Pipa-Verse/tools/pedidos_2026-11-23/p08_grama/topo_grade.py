"""P08 — em cada ponto de uma grade (x,z), a superfície mais alta entre as malhas dadas (mundo) e o tamanho do triângulo.
Uso: python topo_grade.py x0 x1 z0 z1 passo <malha.asset>..."""
import sys, math, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arestas import ler
x0, x1, z0, z1, st = map(float, sys.argv[1:6])
tris = []
for f in sys.argv[6:]:
    P, I = ler(f); nome = os.path.basename(f).split('_', 1)[1][:40]
    if 'LajeNova' in nome or 'Nivel_Baixo' in nome: P = [(p[0] - 10.0, p[1] + 0.25, p[2] + 323.0) for p in P]   # pai Bairro_LajeNova (-10; 0,25; 323)
    for k in range(0, len(I) - 2, 3):
        a, b, c = P[I[k]], P[I[k + 1]], P[I[k + 2]]
        tris.append((nome, a, b, c, max(math.dist(a, b), math.dist(b, c), math.dist(c, a))))
def bary(p, a, b, c):
    d = (b[2] - c[2]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[2] - c[2])
    if abs(d) < 1e-9: return None
    l1 = ((b[2] - c[2]) * (p[0] - c[0]) + (c[0] - b[0]) * (p[1] - c[2])) / d
    l2 = ((c[2] - a[2]) * (p[0] - c[0]) + (a[0] - c[0]) * (p[1] - c[2])) / d
    l3 = 1 - l1 - l2
    return (l1, l2, l3) if min(l1, l2, l3) >= -1e-6 else None
z = z0
while z <= z1:
    x = x0; linha = []
    while x <= x1:
        best = None
        for nome, a, b, c, L in tris:
            if min(a[0], b[0], c[0]) > x or max(a[0], b[0], c[0]) < x or min(a[2], b[2], c[2]) > z or max(a[2], b[2], c[2]) < z: continue
            w = bary((x, z), a, b, c)
            if w is None: continue
            y = w[0] * a[1] + w[1] * b[1] + w[2] * c[1]
            if best is None or y > best[0]: best = (y, nome, L)
        linha.append('(%d,%d) %s y%.1f tri%.0fm' % (x, z, best[1][:22], best[0], best[2]) if best else '(%d,%d) -' % (x, z))
        x += st
    print(' | '.join(linha)); z += st
