# Malhas com arestas-escada (0,25 m) e 0 buracos: estão na cena? há parede (saia) ao longo das arestas-escada?
import os, sys, glob, re, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__))
I07 = os.path.abspath(os.path.join(AQUI, "..", "..", "..", "..", "pedidos_2026-11-29", "i07_calcada")); sys.path.insert(0, I07)
from malha_unity import ler
from analisar import tris_sub
from shapely.geometry import Polygon, LineString, Point
from shapely.ops import unary_union
from shapely import prepared
exec(open(os.path.join(AQUI, "b1_varrer.py"), encoding="utf-8").read().split("for arq in alvos:")[0])   # mesma lista de alvos
S = open(A + "Cenas/ReeloCity.unity", encoding="utf-8").read()
print("%-48s %-6s %8s %8s %8s %s" % ("malha", "cena", "escada", "buracos", "par_esc", "usos (MeshFilter/MeshCollider)"))
for arq in alvos:
    m = ler(arq); W = m["pos"].astype(np.float64); tops = []; wal = []
    for k in range(len(m["subs"])):
        T = tris_sub(m, k)
        if not len(T): continue
        p = W[T]; n = np.cross(p[:,1]-p[:,0], p[:,2]-p[:,0]); L = np.linalg.norm(n,axis=1)+1e-15
        tops += [Polygon(q[:,[0,2]]) for q in p[(abs(n[:,1]/L)>0.9)&(L>1e-9)]]; wal += list(p[abs(n[:,1]/L)<0.2])
    if not tops: continue
    F = unary_union([t.buffer(0) for t in tops]); G = [g for g in getattr(F, "geoms", [F]) if g.geom_type == "Polygon"]
    hol = [Polygon(h) for g in G for h in g.interiors if 1e-4 < Polygon(h).area < 5]
    esc = []
    for g in G:
        c = np.array(g.exterior.coords); d = np.diff(c, axis=0); Ls = np.linalg.norm(d, axis=1)
        ax = ((abs(d[:,0])<1e-4)|(abs(d[:,1])<1e-4)) & (Ls < 2.6) & (np.isclose(np.round(Ls/0.25)*0.25, Ls, atol=2e-3))
        esc += [LineString([c[i], c[i+1]]) for i in np.where(ax)[0]]
    if not esc or hol: continue
    E = prepared.prep(unary_union(esc).buffer(0.003))
    par = sum(1 for q in wal if sum(E.contains(Point(v[0], v[2])) for v in q) == 3)
    guid = re.search(r"guid: (\w+)", open(arq + ".meta", encoding="utf-8").read()).group(1)
    usos = len(re.findall(r"m_Mesh: \{fileID: -?\d+, guid: %s" % guid, S))
    print("%-48s %-6s %8d %8d %8d %d" % (os.path.basename(arq)[:48], "sim" if usos else "não", len(esc), len(hol), par, usos))
