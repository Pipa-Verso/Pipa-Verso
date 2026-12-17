# Quadras do Centro (21, 22, 23, 9): para cada buraco pequeno do topo, quem cobre/está em cima (mesmo teste do a5) e se há parede em volta.
import os, sys, pickle, re, json, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__))
I07 = os.path.abspath(os.path.join(AQUI, "..", "..", "..", "..", "pedidos_2026-11-29", "i07_calcada")); sys.path.insert(0, I07)
from malha_unity import ler
from analisar import tris_sub
from mundo import GO, TR, MF, mundo, caminho
from shapely.geometry import Polygon, box, Point
from shapely.ops import unary_union
from shapely import prepared
mapa = pickle.load(open(os.path.join(I07, "guids.pkl"), "rb"))
go_tr = {t["go"]: k for k, t in TR.items() if not t["stripped"]}
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Recortes/"
def docs_ler(arq, fid):
    txt = open(arq, encoding="utf-8").read(); partes = re.split(r"(\n--- !u!43 &-?\d+\n)", txt)
    if len(partes) == 1: return ler(arq)
    for i in range(1, len(partes), 2):
        if partes[i].strip().endswith("&" + fid):
            tmp = os.path.join(AQUI, "_tmp.asset"); open(tmp, "w", encoding="utf-8", newline="\n").write("%YAML 1.1" + partes[i] + partes[i + 1])
            m = ler(tmp); os.remove(tmp); return m
def classes(W, T):
    p = W[T]; n = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]); L = np.linalg.norm(n, axis=1) + 1e-15; ny = n[:, 1] / L
    return p, ny > 0.9, np.abs(ny) < 0.2
saida = {}
for N in (21, 22, 23, 9):
    cam = "Bairro_Centro/Calcada_quadra_%d" % N
    gs = [k for k, t in TR.items() if not t["stripped"] and caminho(k).endswith(cam)]
    P, R, S = mundo(gs[0]); assert tuple(np.round(R, 5)) == (0, 0, 0, 1) and tuple(S) == (1, 1, 1), (R, S)
    m = ler(A + "Bairro_Centro_Calcada_quadra_%d.asset" % N); W = m["pos"].astype(np.float64) + np.array(P)
    T = np.vstack([tris_sub(m, k) for k in range(len(m["subs"]))]); p, top, wal = classes(W, T)
    F = unary_union([Polygon(q[:, [0, 2]]) for q in p[top]]).buffer(0)
    H = [Polygon(h) for g in getattr(F, "geoms", [F]) if g.geom_type == "Polygon" for h in g.interiors if 1e-3 < Polygon(h).area < 5]
    ytop = float(np.median(p[top][:, :, 1]))
    res = []
    for h in H:
        bx = h.buffer(0.3).bounds; cob = []
        for g, (fid, guid) in MF.items():
            if g not in go_tr or GO.get(g, {}).get("ativo") == "0" or g == TR[gs[0]]["go"]: continue
            arq = mapa.get(guid)
            if not arq or not arq.endswith(".asset") or not os.path.exists(arq) or os.path.getsize(arq) > 80e6: continue
            Pg, Rg, Sg = mundo(go_tr[g])
            if tuple(np.round(Rg, 5)) != (0, 0, 0, 1): continue
            try:
                with open(arq, "rb") as f:
                    f.seek(max(0, os.path.getsize(arq) - 4000)); tail = f.read().decode("utf-8", "ignore")
                mm = re.search(r"m_LocalAABB:\n    m_Center: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}\n    m_Extent: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}", tail)
                if mm:
                    c = np.array([float(v) for v in mm.groups()[:3]]) * np.array(Sg) + np.array(Pg); e = np.array([float(v) for v in mm.groups()[3:]]) * np.abs(np.array(Sg))
                    if c[0] + e[0] < bx[0] or c[0] - e[0] > bx[2] or c[2] + e[2] < bx[1] or c[2] - e[2] > bx[3]: continue
            except Exception: pass
            try: mg = docs_ler(arq, fid)
            except Exception: continue
            if mg is None or mg["nv"] == 0: continue
            Wg = mg["pos"].astype(np.float64) * np.array(Sg) + np.array(Pg)
            _l = [tris_sub(mg, k) for k in range(len(mg["subs"])) if len(tris_sub(mg, k))]; Tg = np.vstack(_l) if _l else None
            if Tg is None: continue
            pg = Wg[Tg]; sel = (pg[:, :, 0].max(1) >= bx[0]) & (pg[:, :, 0].min(1) <= bx[2]) & (pg[:, :, 2].max(1) >= bx[1]) & (pg[:, :, 2].min(1) <= bx[3])
            if not sel.any(): continue
            ps = pg[sel]; u = unary_union([Polygon(q[:, [0, 2]]).buffer(0) for q in ps]); a = u.intersection(h).area
            if a > 1e-6: cob.append(dict(obj=caminho(go_tr[g]), pct=round(100 * a / h.area), y=[round(float(ps[:, :, 1].min()), 3), round(float(ps[:, :, 1].max()), 3)]))
        hp = prepared.prep(h.exterior.buffer(0.003)); npar = sum(1 for q in p[wal] if all(hp.contains(Point(v[0], v[2])) for v in q))
        em_cima = [c for c in cob if c["pct"] > 50 and c["y"][1] >= ytop - 0.05]
        res.append(dict(c=[round(h.centroid.x, 2), round(h.centroid.y, 2)], area=round(h.area, 3), paredes_em_volta=npar, cobre=cob,
                        veredito="objeto em cima: fica" if em_cima else ("buraco aberto com parede: corrigir" if npar else "buraco aberto sem parede: corrigir")))
        print("q%d (%.2f;%.2f) %.3f m² paredes %d -> %s | %s" % (N, h.centroid.x, h.centroid.y, h.area, npar, res[-1]["veredito"], "; ".join("%s %d%% y%s" % (c["obj"].split("/")[-1], c["pct"], c["y"]) for c in cob) or "nada"))
    saida["quadra_%d" % N] = dict(offset=list(P), y_topo=ytop, buracos=res)
json.dump(saida, open(os.path.join(os.path.dirname(AQUI), "centro_buracos.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
