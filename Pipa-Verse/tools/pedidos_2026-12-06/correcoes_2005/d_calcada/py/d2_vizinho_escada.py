# Para quadra_8 e Parque_Calcada_beirarua: o que há do lado de FORA de cada aresta-escada com parede (a 5 cm): piso na mesma altura
# (parede escondida / fresta = espinho) ou chão mais baixo (guia em escada à vista)?
import os, sys, pickle, re, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__))
I07 = os.path.abspath(os.path.join(AQUI, "..", "..", "..", "..", "pedidos_2026-11-29", "i07_calcada")); sys.path.insert(0, I07)
from malha_unity import ler
from analisar import tris_sub
from mundo import GO, TR, MF, mundo, caminho
from shapely.geometry import Polygon, LineString, Point, box
from shapely.ops import unary_union
from shapely import STRtree
mapa = pickle.load(open(os.path.join(I07, "guids.pkl"), "rb")); go_tr = {t["go"]: k for k, t in TR.items() if not t["stripped"]}
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Recortes/"
def docs_ler(arq, fid):
    txt = open(arq, encoding="utf-8").read(); partes = re.split(r"(\n--- !u!43 &-?\d+\n)", txt)
    if len(partes) == 1: return ler(arq)
    for i in range(1, len(partes), 2):
        if partes[i].strip().endswith("&" + fid):
            tmp = os.path.join(AQUI, "_tmp2.asset"); open(tmp, "w", encoding="utf-8", newline="\n").write("%YAML 1.1" + partes[i] + partes[i + 1])
            m = ler(tmp); os.remove(tmp); return m
for nome in ("Bairro_Centro_Calcada_quadra_8", "Bairro_Parque_Calcada_beirarua"):
    arq = A + nome + ".asset"; guid = re.search(r"guid: (\w+)", open(arq + ".meta", encoding="utf-8").read()).group(1)
    gs = [g for g, (f, gu) in MF.items() if gu == guid and g in go_tr]
    if not gs: print(nome, "sem objeto no índice de 29/11"); continue
    P, R, S = mundo(go_tr[gs[0]]); m = ler(arq); W = m["pos"].astype(np.float64) * np.array(S) + np.array(P)
    T = np.vstack([tris_sub(m, k) for k in range(len(m["subs"])) if len(tris_sub(m, k))]); p = W[T]
    n = np.cross(p[:,1]-p[:,0], p[:,2]-p[:,0]); L = np.linalg.norm(n,axis=1)+1e-15; ny = n[:,1]/L
    F = unary_union([Polygon(q[:,[0,2]]).buffer(0) for q in p[ny>0.9]]); G = [g for g in getattr(F,"geoms",[F]) if g.geom_type=="Polygon"]
    esc = []
    for g in G:
        g2 = Polygon(g.exterior.coords[::-1]) if not g.exterior.is_ccw else g
        c = np.array(g2.exterior.coords); d = np.diff(c, axis=0); Ls = np.linalg.norm(d, axis=1)
        ax = ((abs(d[:,0])<1e-4)|(abs(d[:,1])<1e-4)) & (Ls < 2.6) & (np.isclose(np.round(Ls/0.25)*0.25, Ls, atol=2e-3))
        for i in np.where(ax)[0]:
            mid = (c[i]+c[i+1])/2; nr = np.array([d[i,1], -d[i,0]])/Ls[i]   # anel anti-horário: (dz,−dx) aponta para fora
            esc.append((mid, mid + 0.05*nr if not F.contains(Point(*(mid + 0.05*nr))) else mid - 0.05*nr))
    ytop = float(np.median(p[ny>0.9][:,:,1]))
    bx = box(*unary_union([Point(*e[1]) for e in esc]).buffer(1).bounds)
    pis = []
    for g, (fid, gu) in MF.items():
        if g not in go_tr or g == gs[0] or GO.get(g, {}).get("ativo") == "0": continue
        a2 = mapa.get(gu)
        if not a2 or not a2.endswith(".asset") or not os.path.exists(a2) or os.path.getsize(a2) > 80e6: continue
        Pg, Rg, Sg = mundo(go_tr[g])
        if tuple(np.round(Rg, 5)) != (0, 0, 0, 1): continue
        try:
            with open(a2, "rb") as f: f.seek(max(0, os.path.getsize(a2) - 4000)); tail = f.read().decode("utf-8", "ignore")
            mm = re.search(r"m_LocalAABB:\n    m_Center: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}\n    m_Extent: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}", tail)
            if mm:
                c = np.array([float(v) for v in mm.groups()[:3]]) * np.array(Sg) + np.array(Pg); e = np.array([float(v) for v in mm.groups()[3:]]) * np.abs(np.array(Sg))
                if not box(c[0]-e[0], c[2]-e[2], c[0]+e[0], c[2]+e[2]).intersects(bx) or c[1]-e[1] > 0.6: continue
            mg = docs_ler(a2, fid)
        except Exception: continue
        if mg is None or mg["nv"] == 0: continue
        Wg = mg["pos"].astype(np.float64) * np.array(Sg) + np.array(Pg)
        for k in range(len(mg["subs"])):
            Tg = tris_sub(mg, k)
            if not len(Tg): continue
            q = Wg[Tg]; nn = np.cross(q[:,1]-q[:,0], q[:,2]-q[:,0]); LL = np.linalg.norm(nn,axis=1)+1e-15
            q = q[(abs(nn[:,1]/LL) > 0.9) & (q[:,:,1].max(1) < 0.6)]
            pis += [(Polygon(t[:,[0,2]]).buffer(0), float(t[:,1].mean()), caminho(go_tr[g]).split("/")[-1]) for t in q if box(*Polygon(t[:,[0,2]]).bounds).intersects(bx)]
    arv = STRtree([x[0] for x in pis]); cont = {}
    for mid, fora in esc:
        hs = [(pis[j][1], pis[j][2]) for j in arv.query(Point(*fora)) if pis[j][0].contains(Point(*fora))]
        top = max(hs) if hs else (None, "NADA")
        cl = "vazio" if top[0] is None else ("mesma altura (±2 cm)" if top[0] >= ytop - 0.02 else "mais baixo")
        cont.setdefault((cl, top[1]), 0); cont[(cl, top[1])] += 1
    print(nome, "y_topo %.3f, arestas-escada %d:" % (ytop, len(esc)), {"%s / %s" % k: v for k, v in sorted(cont.items(), key=lambda x: -x[1])})
