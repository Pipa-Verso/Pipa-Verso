import os, pickle, numpy as np
from shapely.geometry import Polygon, box
from shapely.ops import unary_union
AQUI = os.path.dirname(os.path.abspath(__file__))
F = pickle.load(open(os.path.join(AQUI,"F_antes.pkl"),"rb"))
V = pickle.load(open(os.path.join(AQUI,"vizinhos.pkl"),"rb"))
def U(chave): return unary_union([Polygon(t[:,[0,2]]).buffer(0) for k,p in V.items() if chave in k for t in p])
A = U("Rua_asfalto |"); C = U("MalhaViaria/Calcadas |"); I = U("Calcada_interna")
for nome, bx in (("SO", box(200,-105,315,-75)), ("NO", box(205,60,280,130))):
    f = F.intersection(bx); a = A.intersection(bx); c = C.intersection(bx); i = I.intersection(bx)
    Ff = unary_union([Polygon(g.exterior) for g in getattr(f,'geoms',[f]) if g.geom_type=='Polygon'])
    print(nome, "F %.2f  F sem buracos %.2f  F∩asfalto %.3f  Ffill∩asfalto %.3f  F∩Calcadas %.3f  F∩interna %.3f" % (f.area, Ff.area, f.intersection(a).area, Ff.intersection(a).area, f.intersection(c).area, f.intersection(i).area))
    tudo = unary_union([Ff, a, c, i]); g = tudo.convex_hull.difference(tudo)
    vaos = [q for q in getattr(g,'geoms',[g]) if q.area>1e-4 and q.distance(Ff)<0.01 and q.distance(a)<0.01]
    print("   vãos entre calçada e asfalto: %d, %.3f m²" % (len(vaos), sum(q.area for q in vaos)))
    # asfalto: a borda dele é lisa? arestas
    for q in getattr(a,'geoms',[a])[:3]:
        cc = np.array(q.exterior.coords); d = np.diff(cc,axis=0); L = np.linalg.norm(d,axis=1)
        print("   asfalto anel", len(cc), "aresta média %.2f m, axiais curtas %d" % (L.mean(), (((abs(d[:,0])<1e-4)|(abs(d[:,1])<1e-4))&(L<1.5)).sum()))
