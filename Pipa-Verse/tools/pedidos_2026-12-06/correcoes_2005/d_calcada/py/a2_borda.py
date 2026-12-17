import os, numpy as np
from shapely.geometry import Polygon, box
from shapely.ops import unary_union
AQUI = os.path.dirname(os.path.abspath(__file__))
d = np.load(os.path.join(AQUI, "arena.npz")); W = d["W"]; T = d["T0"]
p = W[T]; n = np.cross(p[:,1]-p[:,0], p[:,2]-p[:,0]); L = np.linalg.norm(n,axis=1)+1e-15; ny = n[:,1]/L
top = T[ny>0.9]; wal = T[abs(ny)<0.2]
print("alturas topo:", np.unique(np.round(W[top][:,:,1],3), return_counts=True))
F = unary_union([Polygon(W[t][:,[0,2]]) for t in top]).buffer(0)
print("area topo", F.area, "partes", len(getattr(F,'geoms',[F])), "buracos", sum(len(g.interiors) for g in getattr(F,'geoms',[F])))
print("caixa", F.bounds)
import pickle; pickle.dump(F, open(os.path.join(AQUI,"F_antes.pkl"),"wb"))
for nome, bx in (("SO", box(200,-105,315,-75)), ("NO", box(205,60,280,130))):
    g = F.intersection(bx)
    print(nome, "area", round(g.area,2))
    for gg in getattr(g,'geoms',[g]):
        for ring in [gg.exterior]+list(gg.interiors):
            c = np.array(ring.coords)
            # contar arestas axiais curtas (degrau)
            dd = np.diff(c,axis=0); Ls = np.linalg.norm(dd,axis=1)
            ax = (abs(dd[:,0])<1e-4)|(abs(dd[:,1])<1e-4)
            print("  anel", len(c), "arestas axiais", ax.sum(), "<1.5m axiais", (ax&(Ls<1.5)).sum())
