"""06/12/2026 — calçadas do Centro, parte 2: VALAS de asfalto velho dentro da calçada.

O QUE É: objetos Bairro_Centro/Rua_SO_v3, Rua_SO_h3_1, Rua_NE_h1b_1, Rua_SO_v2 (e Rua_NO_v1, que fica: está DEBAIXO de dois prédios,
LP_Predio_Q20_113 e LP_B75_one_facade_building, que se apoiam nele a y 0,02) são SOBRAS das ruas internas velhas
do Centro (Recortes de out/2026; as outras ~45 Rua_* do Centro já são malhas vazias). Ficam a y 0,004–0,024, 15 cm abaixo do tampo
da calçada (0,15), e aparecem como buraco com fundo de asfalto DENTRO da calçada: tiras de 0,25–0,5 m × 33–38 m entre duas
quadras, dois retângulos de 69 e 29 m² na quadra 21 e um poço de 2,8 m² na 22 (valas.py -> valas_*.json).

GERADOR (regra única, sem recorte sobre recorte):
  0. REGIÃO = cada BURACO da calçada do Centro (anel interno da união dos tampos, depois do restaurar.py; exato, com os vértices
     das bordas vizinhas) que NÃO é lote (Lotes_predios_removidos cobre < 50 %) e NÃO tem prédio/torre/loja em cima (nenhum
     Transform Predio*/Torre*/PrediosReais/PrediosNovos/Lojas*/PF_*/Colisores/Terraco* a ≤ 2 m: o pivô do prédio pode ficar fora da pegada) — buracos_restaurado.json;
     MAIS o que fica à mostra de cada sobra de asfalto velho (sobra − calçadas − pista; a do SO_v3 encosta na pista, não é anel fechado);
  1. a região vira TAMPO de calçada da quadra que o cerca (a de maior borda em contato), na altura do tampo vizinho (mediana dos vértices
     de tampo da própria quadra a ≤ 2 m), triangulado por Delaunay restrito ao polígono (shapely), slot neutro (submalha 1 =
     Meio_fio.002), normal (0,1,0), tangente (1,0,0,−1), UV de mundo /1,5 (o das vizinhas). Vértices novos acrescentados ao fim
     do buffer; os de antes não mudam.
  2. borda do tampo novo que encosta na PISTA ganha a parede da guia (−0,08 até o tampo), como as guias do 7b;
  3. as paredes que forravam a vala (entre calçada e vala) ficariam enterradas sob o tampo novo -> saem do índice (nada escondido);
  4. a sobra de asfalto velho é APAGADA (malha fica vazia, como as outras ~45 Rua_* do Centro; visual e colisor são a mesma malha).
Parte de novos/ (saída do restaurar.py). Grava em novos/. Nada em Assets (quem aplica é aplicar.py)."""
import sys, os, re, json, pickle, shutil, numpy as np
from shapely.geometry import Polygon, LineString, Point, shape
from shapely.ops import unary_union
from shapely import constrained_delaunay_triangles
sys.stdout.reconfigure(encoding="utf-8")
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t06b_chao_azul"); import aplicar as T
AQUI = os.path.dirname(os.path.abspath(__file__)); U = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"; NOVOS = os.path.join(AQUI, "novos")
REC = r"Assets\PipaVerse\Cenario\ReeloCity\Recortes"
O = np.array([371.0, 0.0, 371.5])            # posição de todos os objetos do Bairro_Centro
Y_BASE = -0.08                               # pé das guias do 7b (grama da cidade)
SOBRAS = ["Rua_SO_v3", "Rua_SO_h3_1", "Rua_NE_h1b_1", "Rua_SO_v2"]   # Rua_NO_v1 fica (debaixo de prédios)
PREDIO = re.compile(r"^(Predio|Torre|PrediosReais|PrediosNovos|Lojas|PF_|Colisores|Terraco)")
QUADRAS = [n for n in range(3, 27)]
def caminho(nome):
    c = os.path.join(NOVOS, nome)
    return c if os.path.exists(c) else os.path.join(U, REC, nome)
def tampo_e_paredes(m):
    P = m["pos"] + O; tops, walls = [], []
    for si in range(len(m["subs"])):
        for t in T.tris(m, si):
            tri = P[t]; nz = np.cross(tri[1] - tri[0], tri[2] - tri[0]); ln = np.linalg.norm(nz)
            if ln < 1e-12: continue
            if abs(nz[1]) > 0.9 * ln:
                p = Polygon(tri[:, [0, 2]])
                if p.area > 1e-6: tops.append((p, tri))
            elif abs(nz[1]) < 0.3 * ln: walls.append((si, t, tri))
    return tops, walls
BUR = json.load(open(os.path.join(AQUI, "buracos_restaurado.json"), encoding="utf-8"))
CAL_R = pickle.load(open(os.path.join(AQUI, "_cache_restaurado.pkl"), "rb"))["CAL"]
valas = []; pulados = []
for b in BUR:
    q = Polygon(b["poligono"]).buffer(0)
    if b["lote_m2"] >= 0.5 * q.area or any(PREDIO.match(o) for o in b["objetos"]): pulados.append(b); continue
    reg = q.difference(CAL_R)
    for g in (reg.geoms if hasattr(reg, "geoms") else [reg]):
        if g.area >= 0.01: valas.append({"objeto": "buraco %.1f,%.1f" % (g.centroid.x, g.centroid.y), "caixa": [round(v, 2) for v in g.bounds], "poligono": g.__geo_interface__})
VS = json.load(open(os.path.join(AQUI, "valas_restaurado.json"), encoding="utf-8"))
extra = [shape(v["poligono"]).buffer(0) for v in VS if v["objeto"].split("/")[-1] in SOBRAS]
if extra:
    todos = unary_union([shape(v["poligono"]).buffer(0) for v in valas] + extra)
    valas = [{"objeto": "buraco %.1f,%.1f" % (g.centroid.x, g.centroid.y), "caixa": [round(v, 2) for v in g.bounds], "poligono": g.__geo_interface__}
             for g in (todos.geoms if hasattr(todos, "geoms") else [todos]) if g.area >= 0.01]
print("buracos da calçada: %d; a preencher %d; pulados (lote ou prédio em cima) %d: %s" % (len(BUR), len(valas), len(pulados), [(p["x0"], p["z0"], p["objetos"][:1], "lote" if p["lote_m2"] else "") for p in pulados]))
PISTA = pickle.load(open(os.path.join(AQUI, "_pista.pkl"), "rb"))
MAL = {}
for n in QUADRAS:
    nome = f"Bairro_Centro_Calcada_quadra_{n}.asset"
    try: m = T.ler(caminho(nome))
    except SystemExit: continue
    if m["nv"] == 0: continue
    tops, walls = tampo_e_paredes(m)
    if not tops: continue
    MAL[nome] = {"m": m, "tops": tops, "walls": walls, "u": unary_union([p for p, _ in tops]), "add": [], "tirar": set()}
rel = {"valas": [], "paredes_enterradas": {}, "sobras_apagadas": [], "pulados": [{k: p[k] for k in ("x0", "x1", "z0", "z1", "m2", "lote_m2", "objetos")} for p in pulados]}
for v in valas:
    poly = shape(v["poligono"]).buffer(0)
    if poly.area < 0.01: continue
    viz = sorted(((poly.exterior.intersection(d["u"].buffer(0.02)).length, k) for k, d in MAL.items()), reverse=True)
    alvo = viz[0][1]; d = MAL[alvo]
    ys = [tri[:, 1].mean() for p, tri in d["tops"] if p.distance(poly) < 2.0]
    y = float(np.median(ys)) if ys else 0.15
    tris = [t for t in constrained_delaunay_triangles(poly).geoms if t.area > 1e-7]
    d["add"].append({"tris": [np.array(t.exterior.coords)[:3] for t in tris], "y": y})
    # parede da guia nas arestas do polígono que encostam na pista
    guias = []
    cs = np.array(poly.exterior.coords)
    for a, b in zip(cs[:-1], cs[1:]):
        L = np.hypot(*(b - a))
        if L < 0.01: continue
        mid = Point((a + b) / 2)
        if PISTA.distance(mid) < 0.02 and not poly.buffer(-0.001).contains(mid):
            tx, tz = (b - a) / L; nx, nz = tz, -tx                      # normal para fora do polígono
            if poly.contains(Point(mid.x + nx * 0.05, mid.y + nz * 0.05)): nx, nz = -nx, -nz
            guias.append((a, b, (nx, nz)))
    d["add"][-1]["guias"] = guias
    rel["valas"].append({"buraco": v["objeto"], "m2": round(poly.area, 2), "caixa": v["caixa"], "quadra": alvo, "y_tampo": round(y, 3),
                         "triangulos": len(tris), "guias_novas_m": round(sum(np.hypot(*(b - a)) for a, b, _ in guias), 2)})
    print("%-18s %6.2f m² -> tampo na %s (y %.3f): %d tri; guia nova na pista %.2f m" % (v["objeto"], poly.area, alvo, y, len(tris), rel["valas"][-1]["guias_novas_m"]))
# paredes enterradas: forram a borda vala|calçada (≤ 2 cm da borda da vala), longe da pista, e não passam do tampo novo
borda = unary_union([shape(v["poligono"]).buffer(0).exterior for v in valas if shape(v["poligono"]).area >= 0.01])
for k, d in MAL.items():
    for si, t, tri in d["walls"]:
        xz = tri[:, [0, 2]]; dd = [(np.linalg.norm(xz[i] - xz[j]), i, j) for i in range(3) for j in range(i + 1, 3)]; L, i, j = max(dd)
        if L < 1e-4: continue
        sg = LineString([xz[i], xz[j]])
        if borda.buffer(0.02).intersection(sg).length < 0.97 * sg.length: continue
        if PISTA.distance(sg.interpolate(0.5, normalized=True)) < 0.05: continue
        if tri[:, 1].max() > 0.15 + 0.005: continue
        d["tirar"].add((si, tuple(t)))
    if d["tirar"]: rel["paredes_enterradas"][k] = len(d["tirar"]); print("%s: %d triângulos de parede enterrados saem" % (k, len(d["tirar"])))
# grava
def gravar_malha(k, d):
    m = d["m"]; stride = m["stride"]; nv0 = m["nv"]; novos_v = []; novos_t = []
    cache = {}
    def vert(x, y, z, n, t):   # vértice novo, compartilhado entre triângulos novos com a mesma posição/normal (malha leve)
        ch = (round(x, 5), round(y, 5), round(z, 5), n)
        if ch in cache: return cache[ch]
        lx, lz = x - O[0], z - O[2]
        novos_v.append(np.array([lx, y, lz, *n, *t, x / 1.5, z / 1.5], "<f4"))
        cache[ch] = nv0 + len(novos_v) - 1; return cache[ch]
    for a in d["add"]:
        y = a["y"]
        for tri in a["tris"]:
            ids = [vert(px, y, pz, (0, 1, 0), (1, 0, 0, -1)) for px, pz in tri]
            # mesma convenção das malhas do 7b (medida: cross(p1−p0, p2−p0)·normal > 0 em 100 % dos triângulos da quadra 8)
            p0, p1, p2 = [np.array([px, y, pz]) for px, pz in tri]
            if np.cross(p1 - p0, p2 - p0)[1] < 0: ids = [ids[0], ids[2], ids[1]]
            novos_t.append(ids)
        for (ax, az), (bx, bz), (nx, nz) in a["guias"]:
            tg = (-nz, 0, nx, -1); n = (nx, 0, nz)
            q = [vert(ax, y, az, n, tg), vert(bx, y, bz, n, tg), vert(bx, Y_BASE, bz, n, tg), vert(ax, Y_BASE, az, n, tg)]
            P = [np.array([ax, y, az]), np.array([bx, y, bz]), np.array([bx, Y_BASE, bz])]
            t1, t2 = [q[0], q[1], q[2]], [q[0], q[2], q[3]]
            if np.dot(np.cross(P[1] - P[0], P[2] - P[0]), np.array(n)) < 0: t1, t2 = [q[0], q[2], q[1]], [q[0], q[3], q[2]]   # mesma convenção (cross·normal > 0)
            novos_t += [t1, t2]
    if novos_v:
        nb = np.array(novos_v); assert nb.shape[1] * 4 == stride, "layout de vértice diferente de 48 bytes"
        if nv0 + len(nb) > 65535 and m["fmt"] == 0: raise SystemExit("estoura índice de 16 bits: " + k)
        m["raw"] = bytearray(bytes(m["raw"]) + nb.astype("<f4").tobytes()); m["nv"] = nv0 + len(nb)
        m["pos"] = np.vstack([m["pos"], nb[:, :3].astype(np.float64)])
    subs = []
    for si in range(len(m["subs"])):
        Tt = [t for t in T.tris(m, si) if (si, tuple(t)) not in d["tirar"]]
        if si == 1 and novos_t: Tt += novos_t
        subs.append(np.array(Tt, np.int64).reshape(-1, 3))
    txt = T.regravar(m, subs)
    txt = re.sub(r"^    m_VertexCount: \d+$", "    m_VertexCount: %d" % m["nv"], txt, count=1, flags=re.M)
    txt = re.sub(r"^    m_DataSize: \d+$", "    m_DataSize: %d" % (m["nv"] * stride), txt, count=1, flags=re.M)
    lo, hi = m["pos"].min(0), m["pos"].max(0); c, e = (lo + hi) / 2, (hi - lo) / 2
    g = lambda v: "%.9g" % v
    txt = re.sub(r"^  m_LocalAABB:\n    m_Center: \{[^}]*\}\n    m_Extent: \{[^}]*\}$",
                 lambda _: "  m_LocalAABB:\n    m_Center: {x: %s, y: %s, z: %s}\n    m_Extent: {x: %s, y: %s, z: %s}" % tuple(map(g, (*c, *e))), txt, count=1, flags=re.M)
    open(os.path.join(NOVOS, k), "w", encoding="utf-8", newline="\n").write(txt)
    return len(novos_v), len(novos_t)
for k, d in MAL.items():
    if d["add"] or d["tirar"]:
        nv, nt = gravar_malha(k, d); print("gravado novos/%s: +%d vértices, +%d triângulos, −%d paredes enterradas" % (k, nv, nt, len(d["tirar"])))
CAL_D = unary_union([CAL_R] + [shape(v["poligono"]).buffer(0) for v in valas])
for s in SOBRAS:
    nome = f"Bairro_Centro_{s}.asset"; m = T.ler(os.path.join(U, REC, nome))
    tp, _ = tampo_e_paredes(m); u = unary_union([p for p, _ in tp]); fora = u.difference(CAL_D.buffer(0.005)).difference(PISTA.buffer(0.005)).area
    if fora > 0.01: print("sobra %s NÃO apagada: %.2f m² dela ficariam à mostra" % (nome, fora)); continue
    txt = T.regravar(m, [np.zeros((0, 3), np.int64) for _ in m["subs"]])
    open(os.path.join(NOVOS, nome), "w", encoding="utf-8", newline="\n").write(txt); rel["sobras_apagadas"].append(nome)
    print("sobra de asfalto velho APAGADA (malha vazia, visual = colisor):", nome)
json.dump(rel, open(os.path.join(AQUI, "preencher_valas.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False, default=str)
