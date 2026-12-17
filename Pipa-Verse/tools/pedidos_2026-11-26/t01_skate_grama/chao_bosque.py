# T01 2º agente: cobertura do colisor Chao_grama_cidade (ColisorSo 6ada...) no bosque do parque, grade de 1 m.
# Para cada ponto: alturas das faces para CIMA e para BAIXO (raio vertical), e normal. Mostra buracos (sem face p/ cima).
import sys, collections
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t01_t08_skate_bike")
from malha import ler
P, N, idx = ler(sys.argv[1])
X0, X1, Z0, Z1 = 632, 772, 258, 450
T = []
for i in range(0, len(idx) - 2, 3):
    a, b, c = P[idx[i]], P[idx[i+1]], P[idx[i+2]]
    if max(a[0],b[0],c[0]) < X0-1 or min(a[0],b[0],c[0]) > X1+1 or max(a[2],b[2],c[2]) < Z0-1 or min(a[2],b[2],c[2]) > Z1+1: continue
    u = [b[k]-a[k] for k in range(3)]; v = [c[k]-a[k] for k in range(3)]
    x = (u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0]); l = sum(q*q for q in x) ** .5
    if l < 1e-12: continue
    T.append((a, b, c, x[1]/l))
print("tris na área", len(T), "normal.y:", collections.Counter(round(t[3], 3) for t in T).most_common(6))
res = collections.Counter(); ex = {}
for xi in range(X0, X1):
    for zi in range(Z0, Z1):
        px, pz = xi + 0.5, zi + 0.5; hs = []
        for a, b, c, ny in T:
            if abs(ny) < 1e-6: continue
            d = (b[2]-c[2])*(a[0]-c[0]) + (c[0]-b[0])*(a[2]-c[2])
            if abs(d) < 1e-12: continue
            u = ((b[2]-c[2])*(px-c[0]) + (c[0]-b[0])*(pz-c[2])) / d; w = ((c[2]-a[2])*(px-c[0]) + (a[0]-c[0])*(pz-c[2])) / d
            if u < -1e-6 or w < -1e-6 or u + w > 1 + 1e-6: continue
            hs.append((round(a[1]*u + b[1]*w + c[1]*(1-u-w), 3), "cima" if ny > 0 else "baixo", round(abs(ny), 3)))
        k = tuple(sorted(set(hs), reverse=True)); res[k] += 1; ex.setdefault(k, (px, pz))
for k, n in res.most_common(15): print(n, "pts ex.", ex[k], k)
