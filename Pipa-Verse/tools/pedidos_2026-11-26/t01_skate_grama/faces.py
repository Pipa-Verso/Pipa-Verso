# T01: em que altura estão as faces viradas para cima/baixo do Campo.asset (winding do Unity: normal = cross(b-a, c-a)).
import sys, collections
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t01_t08_skate_bike")
from malha import ler
P, N, idx = ler(sys.argv[1])
tris = [idx[i:i+3] for i in range(0, len(idx)-2, 3)]
c = collections.Counter(); area = collections.Counter(); lados = collections.Counter()
for t in tris:
    a, b, cc = (P[k] for k in t); u=[b[i]-a[i] for i in range(3)]; v=[cc[i]-a[i] for i in range(3)]
    x=(u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0]); l=sum(q*q for q in x)**.5 or 1
    ny=round(x[1]/l,2); y=round((a[1]+b[1]+cc[1])/3,2)
    if abs(ny) > 0.5: c[(ny, y)] += 1; area[(ny, y)] += l/2
    else:
        # face de lado: a normal aponta para fora ou para dentro do contorno? guarda (nx,nz) arredondado
        lados[(round(x[0]/l,1), round(x[2]/l,1))] += 1
for k in sorted(c): print("normal.y %+.0f  y=%.2f  tris %d  área %.0f m²" % (k[0], k[1], c[k], area[k]))
print("faces de lado (nx,nz):", lados.most_common(6))
