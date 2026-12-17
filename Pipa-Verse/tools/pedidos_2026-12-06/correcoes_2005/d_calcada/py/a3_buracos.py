import os, pickle, numpy as np
from shapely.geometry import Polygon
AQUI = os.path.dirname(os.path.abspath(__file__))
F = pickle.load(open(os.path.join(AQUI,"F_antes.pkl"),"rb"))
H = []
for g in F.geoms:
    print("parte area %.1f caixa %s ext_vert %d buracos %d" % (g.area, np.round(g.bounds,1), len(g.exterior.coords), len(g.interiors)))
    for h in g.interiors:
        q = Polygon(h); H.append(q)
ar = np.array([h.area for h in H]); print("buracos:", len(H), "area total %.2f" % ar.sum(), "quantis", np.round(np.percentile(ar,[0,25,50,75,90,100]),3))
for h in sorted(H, key=lambda h: h.area)[:]:
    c = h.centroid; b = h.bounds
    print("  %.3f m2  c=(%.2f, %.2f)  lado %.2fx%.2f  vert %d" % (h.area, c.x, c.y, b[2]-b[0], b[3]-b[1], len(h.exterior.coords)-1))
pickle.dump(H, open(os.path.join(AQUI,"buracos_antes.pkl"),"wb"))
