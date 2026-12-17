# Saídas das ruas dos bairros (07/10/2026, Eduardo: "desenhe as saídas das ruas das regiões... saber se estão conectadas às
# entradas da avenida"). Ruas internas = asfalto real da cena (tools/trafego/asfalto.bin, 1 m), deslocado com o bairro para
# a posição nova (rede.json). Saída = asfalto que toca a borda do bairro (faixa de 3 m por dentro). Conectada = alguma
# ligação/via de rede.json começa ou passa a até 5 m do centro da saída, na borda. Gera tools/malha/saidas.json.
import json, os
import numpy as np
from scipy import ndimage
from shapely.geometry import box, Point, LineString, Polygon
from shapely.ops import unary_union
P = os.path.dirname(os.path.abspath(__file__)); T = os.path.join(P, "..", "trafego")
G = json.load(open(os.path.join(T, "asfalto.json"))); NX, NZ, X0, Z0 = G["nx"], G["nz"], G["x0"], G["z0"]
# 07/10: asfalto_nomes.bin (raster_asfalto_nomes.cs) e só as RUAS: o chão pavimentado dos bairros (praças, pátios) tem nome
# de rua/asfalto; tira o que tem mais de 20 m de largura contínua (abertura morfológica com disco de raio 10 m)
IDS = np.fromfile(os.path.join(T, "asfalto_nomes.bin"), dtype=np.int16, count=NX * NZ).reshape(NZ, NX)
PECAS = json.load(open(os.path.join(T, "asfalto_nomes.json"), encoding="utf-8-sig"))["pecas"]
DO_BAIRRO = np.array([("/Bairro_" in pc["nome"]) for pc in PECAS] + [False])   # só ruas que são do bairro (as ligações de hoje saem)
TUDO = DO_BAIRRO[np.where(IDS >= 0, IDS, len(PECAS))]
yy, xx = np.mgrid[-10:11, -10:11]; DISCO = (xx * xx + yy * yy) <= 100
LARGO = ndimage.binary_opening(TUDO, structure=DISCO)
RAW = TUDO & ~ndimage.binary_dilation(LARGO, iterations=1)
RAW = ndimage.binary_opening(RAW, structure=np.ones((2, 2)))      # tira fiapos de 1 m na borda das praças
R = json.load(open(os.path.join(P, "rede.json"), encoding="utf-8"))
vias = [(LineString(v["pts"]), v["dupla"]) for v in R["vias"] if len(v["pts"]) > 1]
saida = {"ruas": {}, "saidas": [], "ligacoes_soltas": []}
pontas_usadas = set()
for n, h in R["bairros_hoje"].items():
    r = R["bairros_novos"][n]; dx, dz = r[0] - h[0], r[2] - h[2]
    sub = RAW[int(h[2] - Z0):int(h[3] - Z0), int(h[0] - X0):int(h[1] - X0)]
    # ruas: linhas de pixels -> retângulos -> união (na posição nova)
    rets = []
    for i in range(sub.shape[0]):
        lin = sub[i]; lab, k = ndimage.label(lin)
        for j in range(1, k + 1):
            idx = np.nonzero(lab == j)[0]
            rets.append(box(h[0] + idx[0] + dx, h[2] + i + dz, h[0] + idx[-1] + 1 + dx, h[2] + i + 1 + dz))
    u = unary_union(rets).simplify(0.4)
    saida["ruas"][n] = [[list(p.exterior.coords)] + [list(hh.coords) for hh in p.interiors] for p in (u.geoms if hasattr(u, "geoms") else [u]) if p.area > 4]
    FX = 15                                                               # faixa de 15 m por dentro da borda
    for lado in ("O", "L", "S", "N"):
        if lado == "O": fx = sub[:, :FX]
        elif lado == "L": fx = sub[:, -FX:][:, ::-1]
        elif lado == "S": fx = sub[:FX, :].T
        else: fx = sub[-FX:, :][::-1, :].T
        # fx: linhas = posição ao longo da borda, colunas = distância da borda (0 = na borda)
        lab, k = ndimage.label(fx)
        for j in range(1, k + 1):
            ii, dd = np.nonzero(lab == j)
            ext = ii.max() - ii.min() + 1
            if ext > 30 or len(ii) < 12: continue                         # rua paralela à borda (anel) ou fiapo
            if dd.max() - dd.min() < 4: continue                          # não entra para dentro: não é saída
            m = (ii.min() + ii.max() + 1) / 2; gap = int(dd.min())          # gap = quanto falta a rua chegar na borda
            if lado in "OL": p = (r[0] if lado == "O" else r[1], h[2] + m + dz)
            else: p = (h[0] + m + dx, r[2] if lado == "S" else r[3])
            pt = Point(p); lig = None
            for vi, (ln, dupla) in enumerate(vias):
                if ln.distance(pt) <= 6.0: lig = vi; break
            if lig is not None: pontas_usadas.add(lig)
            saida["saidas"].append({"bairro": n, "lado": lado, "p": p, "largura": int(ext), "falta": gap, "conectada": lig is not None,
                                    "via": (R["vias"][lig].get("nome") or "ligação %d" % lig) if lig is not None else None})
# ligações (vias de 9 m) que encostam num bairro sem nenhuma saída lá
for vi, (ln, dupla) in enumerate(vias):
    if dupla or vi in pontas_usadas: continue
    for n, r in R["bairros_novos"].items():
        b = box(r[0], r[2], r[1], r[3])
        if ln.distance(b) < 2.0 and ln.length > 3:
            p0 = Point(ln.coords[0]); p1 = Point(ln.coords[-1]); p = p0 if p0.distance(b) < p1.distance(b) else p1
            # a ponta encosta numa rua desenhada do bairro (posição nova, a até 3 m)?
            ruas_b = unary_union([Polygon(q[0], q[1:]) for q in saida["ruas"][n]]) if saida["ruas"][n] else None
            if ruas_b is not None and ruas_b.distance(p) <= 3.0:
                saida["saidas"].append({"bairro": n, "lado": "dentro", "p": (p.x, p.y), "largura": 0, "conectada": True,
                                        "via": R["vias"][vi].get("nome") or "ligação %d" % vi}); continue
            saida["ligacoes_soltas"].append({"bairro": n, "p": (p.x, p.y), "via": R["vias"][vi].get("nome") or "ligação %d" % vi})
# saída isolada: o pedaço de rua onde ela está é pequeno (< 200 m²) e não leva às ruas de dentro do bairro
for x in saida["saidas"]:
    pgs = [Polygon(q[0], q[1:]) for q in saida["ruas"][x["bairro"]]]
    pt = Point(x["p"]); perto = min(pgs, key=lambda g: g.distance(pt)) if pgs else None
    x["isolada"] = bool(perto is not None and perto.area < 200)
json.dump(saida, open(os.path.join(P, "saidas.json"), "w", encoding="utf-8"), ensure_ascii=False)
for n in R["bairros_novos"]:
    s = [x for x in saida["saidas"] if x["bairro"] == n]
    print("%-15s isoladas por dentro %d |" % (n, sum(x.get("isolada", False) for x in s)), end=" ")
    print("%-15s saídas %2d | conectadas %2d | SEM ligação %2d %s" % (n, len(s), sum(x["conectada"] for x in s), sum(not x["conectada"] for x in s),
          [(x["lado"], round(x["p"][0]), round(x["p"][1]), x["largura"]) for x in s if not x["conectada"]]),
          "| ruas que param antes da borda:", [(x["lado"], round(x["p"][0]), round(x["p"][1]), "%d m" % x["falta"]) for x in s if x.get("falta", 0) > 1])
print("ligações sem rua do bairro chegando:", [(x["bairro"], round(x["p"][0]), round(x["p"][1])) for x in saida["ligacoes_soltas"]])
# malhas (earcut) das ruas para o Blender
import mapbox_earcut as earcut
from shapely.geometry import Polygon
malhas = {}
for n, polys in saida["ruas"].items():
    V, Tt = [], []
    u = unary_union([Polygon(p[0], p[1:]) for p in polys])
    for pg in (u.geoms if hasattr(u, "geoms") else [u]):
        aneis = [np.array(pg.exterior.coords[:-1])] + [np.array(hh.coords[:-1]) for hh in pg.interiors]
        pts = np.vstack(aneis); fins = np.cumsum([len(a) for a in aneis]).astype(np.uint32)
        tri = earcut.triangulate_float64(pts, fins).reshape(-1, 3); b = len(V)
        V += [(float(x), float(y)) for x, y in pts]; Tt += [tuple(int(b + t) for t in tr) for tr in tri]
    malhas[n] = {"v": V, "t": Tt}
saida["malhas"] = malhas
json.dump(saida, open(os.path.join(P, "saidas.json"), "w", encoding="utf-8"), ensure_ascii=False)
print("malhas:", {n: len(m["t"]) for n, m in malhas.items()})
