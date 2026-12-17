"""P08 — qual triângulo do chão está sob o ponto (x,z) e o tamanho dele (névoa por vértice interpolada ao longo do triângulo).
Uso: python tri_no_ponto.py X Z <malha.asset> [...] (malhas de PisosCelula estão em coordenadas de mundo)"""
import sys, math, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arestas import ler
X, Z = float(sys.argv[1]), float(sys.argv[2])
def dentro(p, a, b, c):
    def s(p1, p2, p3): return (p1[0] - p3[0]) * (p2[2] - p3[2]) - (p2[0] - p3[0]) * (p1[2] - p3[2])
    d1, d2, d3 = s(p, a, b), s(p, b, c), s(p, c, a)
    return not ((d1 < 0 or d2 < 0 or d3 < 0) and (d1 > 0 or d2 > 0 or d3 > 0))
for f in sys.argv[3:]:
    P, I = ler(f)
    for k in range(0, len(I) - 2, 3):
        a, b, c = P[I[k]], P[I[k + 1]], P[I[k + 2]]
        if dentro((X, 0, Z), a, b, c):
            L = max(math.dist(a, b), math.dist(b, c), math.dist(c, a))
            print('%s: triângulo com aresta maior %.1f m; vértices %s' % (os.path.basename(f)[:60], L, [tuple(round(v, 1) for v in q) for q in (a, b, c)]))
