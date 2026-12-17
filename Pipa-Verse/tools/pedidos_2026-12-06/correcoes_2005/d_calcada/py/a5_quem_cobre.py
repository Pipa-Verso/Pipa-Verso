import os, pickle, numpy as np
from shapely.geometry import Polygon, Point
from shapely.ops import unary_union
AQUI = os.path.dirname(os.path.abspath(__file__))
H = pickle.load(open(os.path.join(AQUI,"buracos_antes.pkl"),"rb"))
V = pickle.load(open(os.path.join(AQUI,"vizinhos.pkl"),"rb"))
U = {k: unary_union([Polygon(t[:,[0,2]]).buffer(0) for t in p]) for k, p in V.items() if "Calcada_externa" not in k}
tot = {}
for h in H:
    c = h.centroid
    if not ((185<c.x<325 and -120<c.y<-65) or (195<c.x<295 and 50<c.y<145)): continue
    cob = []
    for k, u in U.items():
        a = u.intersection(h).area
        if a > 1e-6:
            pp = V[k]; cc = pp[:,:,[0,2]].mean(1); j = np.argmin(np.hypot(cc[:,0]-c.x, cc[:,1]-c.y))
            cob.append("%s %.0f%% y=%.3f" % (k.split("|")[0].split("/")[-1].strip(), 100*a/h.area, pp[j,:,1].mean()))
            tot[k.split("|")[0]] = tot.get(k.split("|")[0],0)+a
    print("(%.2f,%.2f) %.3fm2 :" % (c.x, c.y, h.area), "; ".join(cob) if cob else "NADA (buraco aberto)")
print(tot)
