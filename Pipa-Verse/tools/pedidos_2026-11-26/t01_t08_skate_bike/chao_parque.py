import sys, collections
from malha import ler
P, N, idx = ler(sys.argv[1])
X0, X1, Z0, Z1 = [float(a) for a in sys.argv[2:6]] if len(sys.argv) > 5 else (726, 916, 304, 440)
tris = [idx[i:i+3] for i in range(0, len(idx)-2, 3)]
def nrm(t):
    a, b, c = (P[k] for k in t); u=[b[i]-a[i] for i in range(3)]; v=[c[i]-a[i] for i in range(3)]
    x=(u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0]); l=sum(q*q for q in x)**.5 or 1
    return tuple(q/l for q in x), l/2
dentro=[t for t in tris if all(X0<=P[k][0]<=X1 and Z0<=P[k][2]<=Z1 for k in t)]
print("tris no parque", len(dentro))
ys=collections.Counter(round(P[k][1],2) for t in dentro for k in t); print("alturas", ys.most_common(10))
ns=collections.Counter(round(nrm(t)[0][1],2) for t in dentro); print("normal.y", ns.most_common(10))
ar=[nrm(t)[1] for t in dentro]; print("area min/med/max", min(ar) if ar else 0, sum(ar)/max(1,len(ar)), max(ar) if ar else 0)
