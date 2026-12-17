import os, sys, pickle, numpy as np
import matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
from shapely.geometry import Polygon, box
from shapely.ops import unary_union
AQUI = os.path.dirname(os.path.abspath(__file__))
F = pickle.load(open(os.path.join(AQUI, sys.argv[1] if len(sys.argv)>1 else "F_antes.pkl"),"rb"))
V = pickle.load(open(os.path.join(AQUI,"vizinhos.pkl"),"rb"))
A = unary_union([Polygon(t[:,[0,2]]).buffer(0) for k,p in V.items() if "Rua_asfalto |" in k for t in p])
I = unary_union([Polygon(t[:,[0,2]]).buffer(0) for k,p in V.items() if "Calcada_interna" in k for t in p])
def desenha(ax, g, **kw):
    for q in getattr(g,'geoms',[g]):
        if q.geom_type!='Polygon': continue
        ax.fill(*q.exterior.xy, **kw)
        for h in q.interiors: ax.fill(*h.xy, color="red")
out = sys.argv[2] if len(sys.argv)>2 else "antes"
for nome, bx in (("SO", box(225,-92,250,-80)), ("NO", box(205,62,235,92))):
    fig, ax = plt.subplots(figsize=(12,7)); desenha(ax, A.intersection(bx), color="#444", alpha=.6); desenha(ax, I.intersection(bx), color="#8a8", alpha=.7)
    desenha(ax, F.intersection(bx), color="#e8c890", alpha=.8, ec="k", lw=.5); ax.set_aspect("equal"); ax.set_title(nome+" cinza=asfalto bege=Calcada_externa verde=interna vermelho=buraco")
    fig.savefig(os.path.join(AQUI, "..", "mapa_%s_%s.png" % (out, nome)), dpi=80); plt.close(fig)
