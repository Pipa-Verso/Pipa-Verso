# T12b: ruas da Vila (asfalto da biblioteca Vila_Mapa_ChaoIrregular.asset, asfalto_obj3_*.001) -> polígono + eixos (esqueleto).
import re, numpy as np, pickle
from shapely.geometry import Polygon, LineString
from shapely.ops import unary_union, linemerge
from skimage.morphology import skeletonize
from skimage.draw import polygon as rpoly
FMT = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
tx = open(r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Mapa_ChaoIrregular.asset", encoding="utf-8").read()
ps = []; zmin = []
for m in re.finditer(r"--- !u!43 &(-?\d+)\n(.*?)(?=\n--- !u!|\Z)", tx, re.S):
    b = m.group(2); nome = re.search(r"m_Name: (.*)", b).group(1).strip()
    if not nome.startswith("asfalto"): continue
    nv = int(re.search(r"m_VertexCount: (\d+)", b).group(1)); st = 0
    for s_, o_, f_, d_ in re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", b):
        if int(s_) == 0 and int(d_) & 15: st = max(st, int(o_) + FMT[int(f_)] * (int(d_) & 15))
    raw = np.frombuffer(bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]*)", b).group(1)), np.uint8); st = min(st, len(raw) // nv)
    P = np.frombuffer(raw[: nv * st].reshape(nv, st)[:, :12].tobytes(), np.float32).reshape(nv, 3).astype(np.float64)[:, [0, 2, 1]]
    fmt = int(re.search(r"m_IndexFormat: (\d+)", b).group(1)); I = np.frombuffer(bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]*)", b).group(1)), np.uint32 if fmt == 1 else np.uint16).astype(np.int64)
    for fb, ic, tp, bv in re.findall(r"firstByte: (\d+)\n\s+indexCount: (\d+)\n\s+topology: (\d+)\n\s+baseVertex: (\d+)", b):
        if int(tp): continue
        s0 = int(fb) // (4 if fmt == 1 else 2)
        for t in I[s0:s0 + int(ic)].reshape(-1, 3) + int(bv):
            p = Polygon(P[t][:, :2])
            if p.area > 1e-4: ps.append(p)
    print(nome, nv, P.min(0).round(1), P.max(0).round(1))
ASF = unary_union(ps).buffer(0.05).buffer(-0.05)
print("área", round(ASF.area), ASF.bounds)
# esqueleto
R = 0.25; x0, y0, x1, y1 = ASF.bounds; W, H = int((x1 - x0) / R) + 3, int((y1 - y0) / R) + 3
img = np.zeros((H, W), bool)
for g in getattr(ASF, "geoms", [ASF]):
    for ring in [g.exterior]:
        c = np.array(ring.coords); rr, cc = rpoly((c[:, 1] - y0) / R + 1, (c[:, 0] - x0) / R + 1, img.shape); img[rr, cc] = True
    for ring in g.interiors:
        c = np.array(ring.coords); rr, cc = rpoly((c[:, 1] - y0) / R + 1, (c[:, 0] - x0) / R + 1, img.shape); img[rr, cc] = False
sk = skeletonize(img); yy, xx = np.nonzero(sk); pts = np.c_[(xx - 1) * R + x0, (yy - 1) * R + y0]
# só esqueleto com largura de rua ≥ 2,5 m (tira os galhos dos cantos)
from scipy.ndimage import distance_transform_edt
dt = distance_transform_edt(img) * R; larg = dt[yy, xx] * 2; ok = larg >= 2.5
pickle.dump(dict(ASF=ASF, eixo_pts=pts[ok], larg=larg[ok]), open("vila_ruas.pkl", "wb"))
print("pontos de eixo", ok.sum(), "largura mediana", np.median(larg[ok]).round(2))
