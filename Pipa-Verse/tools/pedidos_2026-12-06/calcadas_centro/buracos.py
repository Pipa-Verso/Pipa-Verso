# 06/12 — SÓ LEITURA: buracos DENTRO das calçadas do Centro (não na beira da rua) e o que está em cima de cada um (objetos da cena
# cujo Transform cai no buraco ± 2 m). Para separar "buraco sob prédio/torre (não se vê)" de "buraco à mostra".
import sys, os, re, json, pickle, numpy as np
from shapely.geometry import Point, Polygon
sys.stdout.reconfigure(encoding="utf-8")
AQUI = os.path.dirname(os.path.abspath(__file__))
pref = sys.argv[1] if len(sys.argv) > 1 else "depois_previa"
G = pickle.load(open(os.path.join(AQUI, f"_cache_{pref}.pkl"), "rb"))
CAL = G["CAL"]; ASF = G["ASF"]
bur = []
for p in (CAL.geoms if hasattr(CAL, "geoms") else [CAL]):
    for h in p.interiors:
        q = Polygon(h)
        if q.area > 0.05: bur.append(q)
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-12-01\09_faixa_pedestre\cena_faixas.py", encoding="utf-8").read()
src = src.split("saida = []")[0].replace('CENA = sys.argv[1] if len(sys.argv) > 1 else', 'CENA =')
g = {"__name__": "x"}; exec(src, g)
go2tr, mundo = g["go2tr"], g["mundo"]
pos = []
for go, tr in go2tr.items():
    try: P, R, S, A, nomes = mundo(tr)
    except Exception: continue
    if not A: continue
    if 200 < P[0] < 540 and 200 < P[2] < 540: pos.append((P, "/".join(nomes)))
out = []
for i, q in enumerate(sorted(bur, key=lambda q: -q.area)):
    b = q.bounds; perto = sorted({"/".join(n.split("/")[2:4]) if n.count("/") >= 2 else n for P, n in pos if q.buffer(float(os.environ.get('BURACO_FOLGA', '2.0'))).contains(Point(P[0], P[2]))})
    from shapely.geometry import box as _b
    lote = q.intersection(G['LOTE']).area; asf = q.intersection(ASF).area
    out.append({"poligono": [list(map(float, c)) for c in q.exterior.coords], "lote_m2": round(lote, 2), "asfalto_m2": round(asf, 2), "x0": round(b[0], 1), "x1": round(b[2], 1), "z0": round(b[1], 1), "z1": round(b[3], 1), "m2": round(q.area, 1), "objetos": perto[:12]})
    print(out[-1])
json.dump(out, open(os.path.join(AQUI, f"buracos_{pref}.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
