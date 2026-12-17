# Conferência pela conta: antes (d_calcada/antes) × depois (d_calcada/Assets). Só leitura.
import os, sys, json, numpy as np
from shapely.geometry import Polygon, Point
from shapely.ops import unary_union
from shapely import STRtree, prepared
AQUI = os.path.dirname(os.path.abspath(__file__)); PASTA = os.path.dirname(AQUI)
I07 = os.path.abspath(os.path.join(AQUI, "..", "..", "..", "..", "pedidos_2026-11-29", "i07_calcada")); sys.path.insert(0, I07)
from malha_unity import ler
from analisar import tris_sub
OFF = np.array([371.0, 0.0, 49.0])
ALVOS = ["Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Calcada_externa_T1.asset",
         "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Arena_Calcada_interna_001.asset"]
CENTRO = json.load(open(os.path.join(PASTA, "centro_buracos.json"), encoding="utf-8")); OFFS = {}
for q, d in CENTRO.items():
    if any(b["veredito"].endswith("corrigir") for b in d["buracos"]):
        ra = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Centro_Calcada_%s.asset" % q; ALVOS.append(ra); OFFS[os.path.basename(ra)] = np.array(d["offset"])
def medir(arq):
    m = ler(arq); W = m["pos"].astype(np.float64) + OFFS.get(os.path.basename(arq), OFF)
    T = np.vstack([tris_sub(m, k) for k in range(len(m["subs"]))]); p = W[T]
    n = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]); L = np.linalg.norm(n, axis=1) + 1e-15; ny = n[:, 1] / L
    top, wal = ny > 0.9, np.abs(ny) < 0.2
    tp = [Polygon(q[:, [0, 2]]) for q in p[top]]
    F = unary_union(tp).buffer(0); G = [g for g in getattr(F, "geoms", [F]) if g.geom_type == "Polygon"]
    soma = sum(t.area for t in tp)
    ext = unary_union([Polygon(g.exterior) for g in G])
    hol = [Polygon(h) for g in G for h in g.interiors if 1e-4 < Polygon(h).area < 5]
    # parede interna = parede cujo topo tem calçada dos DOIS lados (a 5 cm, para fora e para dentro da face)
    Fp = prepared.prep(F); internas = []; tops_y = []
    for q in p[wal]:
        alto = q[q[:, 1] > q[:, 1].min() + 0.03]
        if len(alto) < 2: continue
        a, b = alto[0][[0, 2]], alto[1][[0, 2]]; mid = (a + b) / 2; d = b - a; Ld = np.hypot(*d)
        if Ld < 1e-4: continue
        nr = np.array([d[1], -d[0]]) / Ld
        if Fp.contains(Point(*(mid + 0.05 * nr))) and Fp.contains(Point(*(mid - 0.05 * nr))): internas.append(mid)
    return dict(nv=m["nv"], tri=len(T), tri_topo=int(top.sum()), tri_parede=int(wal.sum()), area_topo=round(F.area, 3),
                soma_tri_topo=round(soma, 3), sobreposicao_m2=round(soma - F.area, 4), area_contorno=round(ext.area, 3),
                perimetro_externo=round(sum(g.exterior.length for g in G), 3), buracos_pequenos=len(hol),
                buracos_pequenos_m2=round(sum(h.area for h in hol), 3), paredes_internas=len(internas),
                normal_para_baixo=int((ny < -0.9).sum()), y_topo=[round(float(p[top][:, :, 1].min()), 3), round(float(p[top][:, :, 1].max()), 3)]), ext, internas, hol
out = {}
for a in ALVOS:
    r0, e0, i0, h0 = medir(os.path.join(PASTA, "antes", a)); r1, e1, i1, h1 = medir(os.path.join(PASTA, a))
    r = dict(antes=r0, depois=r1, contorno_dif_simetrica_m2=round(e0.symmetric_difference(e1).area, 6),
             buracos_restantes=[[round(h.centroid.x, 2), round(h.centroid.y, 2), round(h.area, 3)] for h in h1],
             paredes_internas_restantes=[[round(float(x), 2), round(float(z), 2)] for x, z in i1[:40]])
    # nas duas regiões das fotos
    for nome, (x0, x1, z0, z1) in (("sudoeste", (207, 309, -99.5, -80.5)), ("noroeste", (210, 273, 66, 127.5))):
        r["buracos_%s" % nome] = (sum(1 for h in h0 if x0 <= h.centroid.x <= x1 and z0 <= h.centroid.y <= z1), sum(1 for h in h1 if x0 <= h.centroid.x <= x1 and z0 <= h.centroid.y <= z1))
        r["paredes_internas_%s" % nome] = (sum(1 for q in i0 if x0 <= q[0] <= x1 and z0 <= q[1] <= z1), sum(1 for q in i1 if x0 <= q[0] <= x1 and z0 <= q[1] <= z1))
    out[a] = r
    print(os.path.basename(a)); [print("  ", k, v) for k, v in r.items() if k not in ("buracos_restantes", "paredes_internas_restantes")]
    print("   buracos que ficam:", r["buracos_restantes"]); print("   paredes internas que ficam (até 40):", r["paredes_internas_restantes"])
json.dump(out, open(os.path.join(PASTA, "conferir.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
