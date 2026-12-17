# I07c — conferência pela conta do piso novo (o que era remendo) e do remendo tirado.
#  - piso novo × outros pisos (estado depois do i07b): coplanar (±5 mm) / saliente (outro piso 0,5 mm–30 cm acima) nas
#    partes sobrepostas (geometria da sobreposição);
#  - camada dupla: piso novo sobre piso novo (área de sobreposição > 1 cm²);
#  - buraco: em cada triângulo de remendo tirado, 15 pontos internos têm de ter chão depois (piso novo ou outro piso).
import os, sys, json, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(AQUI, "..", "i07_calcada")); sys.path.insert(0, AQUI)
os.environ["I07C_RODADA"] = "1"
import gerar_c as C
from analisar import tris_sub
from shapely.geometry import Polygon, Point
from shapely import STRtree
rel = json.load(open(os.path.join(AQUI, "novos_c", "relatorio_c.json"), encoding="utf-8"))
def novo(rp): return os.path.join(AQUI, "novos_c", rel["arquivos"][rp]["novo"])
base = C.Pisos()   # depois do i07b (sem o piso novo)
def plano(p, x, z):
    a, b, c = p; v0 = b - a; v1 = c - a; d = v0[0] * v1[2] - v0[2] * v1[0]
    if abs(d) < 1e-14: return None
    u = ((x - a[0]) * v1[2] - (z - a[2]) * v1[0]) / d; v = (v0[0] * (z - a[2]) - v0[2] * (x - a[0])) / d
    return a[1] + u * v0[1] + v * v1[1]
novos_tri = []
for rp in (C.RP_CAL, C.RP_ASF, C.RP_CAN):
    if rp not in rel["arquivos"]: continue
    a = C.ler(C.depois_b(rp)); b = C.ler(novo(rp)); Pb = b["pos"].astype(np.float64)
    for k in range(len(b["subs"])):
        na = a["subs"][k]["indexCount"] // 3 if k < len(a["subs"]) else 0
        T = tris_sub(b, k)[na:]
        novos_tri += [Pb[t] for t in T]
print("triângulos de piso novo:", len(novos_tri), flush=True)
# inclinados: triângulo de piso novo com |ny| <= 0,9 (posições como gravadas, float32)
incl = []
for p in novos_tri:
    n = np.cross(p[1] - p[0], p[2] - p[0]); L = np.linalg.norm(n)
    if L < 1e-15 or abs(n[1]) / L <= 0.9: incl.append((round(float(p[:, 0].mean()), 3), round(float(p[:, 2].mean()), 3), round(float(abs(n[1]) / L) if L else 0.0, 3), round(L / 2 * 1e4, 4)))
print("inclinados (ny<=0,9):", len(incl), incl[:20], flush=True)
copl = sal = 0; ex = []
pols = [Polygon([(v[0], v[2]) for v in p]) for p in novos_tri]
for p, q in zip(novos_tri, pols):
    if q.area < 1e-8: continue
    for j in base.indices(q.bounds):
        f = base.T[j]; fq = Polygon([(v[0], v[2]) for v in f])
        if not fq.intersects(q): continue
        it = fq.intersection(q)
        if it.area < 1e-6: continue
        pt = it.representative_point(); yn = plano(p, pt.x, pt.y); yf = plano(f, pt.x, pt.y)
        if yn is None or yf is None: continue
        if abs(yf - yn) <= 0.005: copl += 1; ex.append((round(pt.x, 2), round(pt.y, 2), "coplanar"))
        elif 0.005 < yf - yn <= 0.30: sal += 1; ex.append((round(pt.x, 2), round(pt.y, 2), "outro piso acima %.3f" % (yf - yn)))
arv = STRtree(pols); dupla = 0
for i, q in enumerate(pols):
    if q.area < 1e-8: continue
    for j in arv.query(q):
        if j > i and pols[j].area > 1e-8 and q.intersection(pols[j]).area > 1e-4: dupla += 1
# buraco: remendo tirado nas rodadas
pre0 = C.ler(C.depois_b(C.RP_PRE)); pre1 = C.ler(novo(C.RP_PRE)); P0 = pre0["pos"].astype(np.float64)
fica = set()
for k in range(len(pre1["subs"])):
    for t in tris_sub(pre1, k): fica.add(tuple(t.tolist()))
C.RODADA = 9; C2 = C; depois = C.Pisos(ny_min=0.9)   # estado depois do i07c (atual() lê novos_c/ quando RODADA > 1); buraco = nenhuma face de CHÃO (ny > 0,9) no ponto
print("depois: Calcadas de", C.atual(C.RP_CAL), flush=True)
W = [(i / 7, j / 7) for i in range(1, 7) for j in range(1, 7 - i)]
tirados = buraco = na_aresta = amostras = 0; exb = []; exa = []
for k in range(len(pre0["subs"])):
    T = tris_sub(pre0, k)
    if not len(T): continue
    up = set(map(tuple, np.vstack([C2.G.faces(P0, T, 1), C2.G.faces(P0, T, -1)]).tolist()))
    for t in T:
        tt = tuple(t.tolist())
        if tt in fica or tt not in up: continue
        p = P0[t]
        if p[:, 1].max() > 0.5: continue
        tirados += 1
        for u, v in W:
            q = p[0] + u * (p[1] - p[0]) + v * (p[2] - p[0])
            # régua original: o ponto exato, face de chão ny > 0,9, sem folga. Ponto EXATAMENTE na aresta (o arredondamento da
            # conta baricêntrica o põe 1e-9 fora): vale se um triângulo de chão vizinho o contém com a borda (distância 0, shapely covers)
            amostras += 1
            if depois.todas(q[0], q[2]): continue
            if any(Polygon([(w[0], w[2]) for w in depois.T[j]]).covers(Point(q[0], q[2]))
                   for j in depois.idx.get((int(np.floor(q[0] / 2)), int(np.floor(q[2] / 2))), [])):
                na_aresta += 1; exa.append((round(q[0], 4), round(q[2], 4))); continue
            buraco += 1; exb.append((round(q[0], 4), round(q[2], 4))); break
res = dict(piso_novo_tri=len(novos_tri), inclinados=len(incl), ex_inclinados=incl[:50], coplanar=copl, saliente=sal, camada_dupla=dupla, remendo_tirado_tri=tirados,
           amostras=amostras, buraco=buraco, pontos_na_aresta=na_aresta, ex=ex[:10], ex_buraco=exb[:10], ex_aresta=exa[:20])
print(res); json.dump(res, open(os.path.join(AQUI, "conferir_c.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
