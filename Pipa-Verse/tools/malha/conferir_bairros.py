import json, numpy as np
from shapely.geometry import LineString, Polygon
T = "../trafego/"; G = json.load(open(T + "asfalto.json")); NX, NZ, X0, Z0 = G["nx"], G["nz"], G["x0"], G["z0"]
RAW = np.fromfile(T + "asfalto.bin", dtype=np.uint8, count=NX * NZ).reshape(NZ, NX).astype(bool)
R = json.load(open("rede.json", encoding="utf-8")); B = json.load(open("ruas_bairros.json", encoding="utf-8"))
def d(n): h, v = R["bairros_hoje"][n], R["bairros_novos"][n]; return v[0] - h[0], v[2] - h[2]
def asf(x, z): i, j = int(round(x - X0)), int(round(z - Z0)); return 0 <= i < NX and 0 <= j < NZ and RAW[max(0,j-1):j+2, max(0,i-1):i+2].any()
for r in B["ruas"]:
    dx, dz = d(r["bairro"]); ln = LineString(r["pts"]); n = max(2, int(ln.length / 2)); ok = 0
    for k in range(n):
        p = ln.interpolate(k * ln.length / (n - 1)); ok += asf(p.x - dx, p.y - dz)
    print(f"{r['nome']:28s} {r['classe']:10s} {ln.length:6.0f} m  sobre asfalto: {100 * ok / n:5.1f} %")
ruim = []
for p in B["predios"]:
    dx, dz = d(p["bairro"]); pol = Polygon([(x - dx, y - dz) for x, y in p["pol"]]).buffer(-0.5)
    if pol.is_empty: continue
    x0, y0, x1, y1 = pol.bounds; n = sum(asf(x, z) and pol.contains(__import__("shapely").geometry.Point(x, z)) for x in np.arange(x0, x1, 1.0) for z in np.arange(y0, y1, 1.0))
    if n > 3: ruim.append((p["nome"], n))
print("prédios em cima de asfalto HOJE:", len(ruim), ruim[:30])
