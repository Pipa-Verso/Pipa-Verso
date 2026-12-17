# I07 — o MESMO defeito em outras calçadas do mapa (cena de hoje, antes da correção):
#  (1) duas malhas de calçada lado a lado (MalhaViaria/Calcadas x calçada própria de bairro/recorte): comprimento da emenda,
#      fresta aberta (vão de 0,5 mm a 10 cm entre as duas), degrau de altura e ladrilho diferente (UV por metro);
#  (2) Preenchimento_frestas coplanar (|dy| <= 5 mm) ou acima de qualquer piso visível, agrupado em quadrados de 20 m.
import numpy as np, pickle, os, re, collections, json
from shapely.geometry import Polygon, Point
from shapely.ops import unary_union
from malha_unity import ler
from analisar import tris_sub
from mundo import GO, TR, MF, MR, mundo, caminho
from uv import uv0
AQUI = os.path.dirname(os.path.abspath(__file__))
mapa = pickle.load(open(os.path.join(AQUI, "guids.pkl"), "rb"))

def topo(P, T):
    a, b, c = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]; n = np.cross(b - a, c - a); L = np.linalg.norm(n, axis=1) + 1e-12
    return T[(np.abs(n[:, 1]) / L > 0.9) & (L > 2e-7)]

def pegada(P, T):
    return unary_union([Polygon([(p[0], p[2]) for p in P[t]]) for t in T]).buffer(0)

def uvm(U, P, T):
    d = []
    for t in T[:400]:
        a, b, c = P[t]; A = np.linalg.norm(np.cross(b - a, c - a)) / 2
        ua, ub, uc = U[t]; Au = abs((ub[0] - ua[0]) * (uc[1] - ua[1]) - (uc[0] - ua[0]) * (ub[1] - ua[1])) / 2
        if A > 1e-4: d.append(np.sqrt(Au / A))
    return float(np.median(d)) if d else None

# Calcadas da MalhaViaria
cal_p = mapa["5dca9923dfc9bdd49916e7b28916a175"]
mC, UC = uv0(cal_p); PC = mC["pos"].astype(float)
TCt = np.vstack([topo(PC, tris_sub(mC, k)) for k in range(4) if len(tris_sub(mC, k))])
C = pegada(PC, TCt); print("Calcadas: %.0f m²" % C.area)
from shapely import STRtree
cpols = [Polygon([(p[0], p[2]) for p in PC[t]]) for t in TCt]; arv = STRtree(cpols)
def y_calc(x, z):
    for j in arv.query(Point(x, z)):
        t = TCt[j]; a, b, c = PC[t]; v0 = b - a; v1 = c - a; d = v0[0] * v1[2] - v0[2] * v1[0]
        if abs(d) < 1e-12: continue
        u = ((x - a[0]) * v1[2] - (z - a[2]) * v1[0]) / d; v = (v0[0] * (z - a[2]) - v0[2] * (x - a[0])) / d
        if u >= -1e-6 and v >= -1e-6 and u + v <= 1 + 1e-6: return a[1] + u * v0[1] + v * v1[1]
    return None

go2tr = {t["go"]: k for k, t in TR.items() if not t["stripped"]}
NOMES = re.compile(r"^(Calcada_|Piso_quarteiroes|Praca_Piso|SM_Calcada|.*_Rua_Calcada$|Calcada$)")
linhas = []
for g, t in GO.items():
    if g not in MF or g not in go2tr or not NOMES.match(t["nome"]) or t["nome"] == "Calcadas": continue
    fid, guid = MF[g]; p = mapa.get(guid)
    if not p or not p.endswith(".asset") or fid != "4300000": continue
    m = ler(p)
    if m["nv"] == 0: continue
    Pw, Rq, S = mundo(go2tr[g])
    if tuple(np.round(Rq, 6)) != (0, 0, 0, 1) and tuple(np.round(Rq, 6)) != (0.0, 0.0, 0.0, 1.0): continue
    P = m["pos"].astype(float) * np.array(S) + np.array(Pw)
    T = np.vstack([topo(P, tris_sub(m, k)) for k in range(len(m["subs"])) if len(tris_sub(m, k))]) if len(m["subs"]) else np.zeros((0, 3), int)
    if not len(T): continue
    A_ = pegada(P, T)
    if A_.distance(C) > 0.1: continue
    sob = A_.intersection(C).area
    zona = A_.buffer(0.1).intersection(C.buffer(0.1))
    vao = zona.difference(A_.union(C)).area
    emenda = A_.boundary.intersection(C.buffer(0.1)).length
    if emenda < 1.0 and sob < 0.5: continue
    # degrau: altura das duas nos pontos da emenda (a cada ~2 m)
    deg = []
    lin = A_.boundary.intersection(C.buffer(0.12))
    for geo in (lin.geoms if hasattr(lin, "geoms") else [lin]):
        if geo.length == 0: continue
        for s in np.arange(0, geo.length, 2.0):
            q = geo.interpolate(s); yc = None
            for dx, dz in ((0.06, 0), (-0.06, 0), (0, 0.06), (0, -0.06)):
                yc = y_calc(q.x + dx, q.y + dz)
                if yc is not None and not A_.contains(Point(q.x + dx, q.y + dz)): break
                yc = None
            ya = None
            for j, tt in enumerate(T):
                pass
            if yc is not None:
                # altura da malha do bairro: vértice mais perto
                k = np.argmin((P[:, 0] - q.x) ** 2 + (P[:, 2] - q.y) ** 2); ya = P[k, 1]
                deg.append(ya - yc)
    try: _, U = uv0(p); ua = uvm(U, P, T)
    except Exception: ua = None
    deg = np.array(deg) if deg else np.zeros(1)
    b = A_.intersection(C.buffer(0.12)).bounds
    linhas.append(dict(objeto=caminho(go2tr[g]), malha=os.path.basename(p), emenda_m=round(emenda, 1), fresta_m2=round(vao, 3),
                       sobreposicao_m2=round(sob, 2), degrau_cm_mediana=round(float(np.median(deg)) * 100, 1),
                       degrau_cm_max=round(float(np.abs(deg).max()) * 100, 1), ladrilho_m=round(1 / ua, 2) if ua else None,
                       caixa=[round(v, 1) for v in b]))
linhas.sort(key=lambda r: -(r["emenda_m"]))
print("Calcadas: ladrilho %.2f m" % (1 / uvm(UC, PC, TCt)))
for r in linhas: print(r)
json.dump(linhas, open(os.path.join(AQUI, "mesmo_defeito_emendas.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)

# (2) Preenchimento coplanar / acima do piso visível (raster de 0,25 m já medido: preench_sobre.pkl, furos_por_malha.pkl)
ps = pickle.load(open(os.path.join(AQUI, "preench_sobre.pkl"), "rb"))
g = collections.defaultdict(lambda: [0, 0])
for k, r in ps.items():
    for (gx, gz), d in r["sob"]:
        key = (int(gx * .25 // 20) * 20, int(gz * .25 // 20) * 20, r["nome"])
        if abs(d) <= 0.005: g[key][0] += 1
        elif d > 0.005: g[key][1] += 1
out = sorted(((k, v) for k, v in g.items() if v[0] + v[1] > 0), key=lambda kv: -(kv[1][0] + kv[1][1]))
print("\nPreenchimento_frestas coplanar(±5 mm)/acima da Calcadas — quadrados de 20 m (x, z, material): m² coplanar, m² acima")
for (x, z, n), (a, b) in out: print("  x %4d…%4d z %4d…%4d %-24s %.2f  %.2f" % (x, x + 20, z, z + 20, n, a / 16, b / 16))
