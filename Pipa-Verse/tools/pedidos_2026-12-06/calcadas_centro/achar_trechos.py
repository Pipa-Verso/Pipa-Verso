# 06/12/2026 — "tem um monte de calçada no centro sem calçada" (Eduardo). SÓ LEITURA da cena do disco.
# Acha TODO trecho de beira de asfalto do Centro que não tem calçada ao lado.
# 1) cena_na_caixa.json (cena_na_caixa.py 180 560 180 560) -> objetos com renderer ativo na caixa do Centro;
# 2) cada malha de chão vira polígonos 2D da face de CIMA (normal |ny| > 0,9, y < 1 m), por classe:
#    ASF (MalhaViaria/Asfalto + Bairro_Centro/Rua_*), CAL (Calcadas, Calcada_quadra*, Calcada_encosto_T1, Preenchimento_frestas),
#    CANT (canteiros/ilhas), LOTE (Quadras_novas_lotes, Lotes_predios_removidos), PRED (pegada dos prédios: casco 2D dos
#    vértices até 3 m de altura);
# 3) a borda do ASF é amostrada a cada 0,5 m; em cada ponto olha 0,35 m PARA FORA do asfalto:
#    CAL -> ok; CANT -> ok (canteiro); ASF -> ok (continua rua); senão: "SEM CALÇADA" (com o que tem ali: lote, prédio, grama, nada).
# 4) pontos SEM CALÇADA vizinhos (≤ 1,2 m) viram TRECHOS, com coordenadas e comprimento.
# Uso: python achar_trechos.py [saida_prefixo] [--cache]   (USAR_NOVOS=1: lê as malhas de novos/ no lugar das de Assets = o depois)
import sys, os, json, re, pickle, numpy as np
from shapely.geometry import Polygon, Point, MultiPolygon, LineString
from shapely.ops import unary_union
from shapely import STRtree, prepared
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t09_t10_rua"); import malha_unity as MU
AQUI = os.path.dirname(os.path.abspath(__file__)); A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
X0, X1, Z0, Z1 = map(float, os.environ.get("CAIXA", "190,552,192,549").split(","))   # Centro + anel + calçada de fora do anel (Bairro_Centro: calçadas de 214,9 a 527,1)
pref = sys.argv[1] if len(sys.argv) > 1 and not sys.argv[1].startswith("--") else "antes"
JS = os.environ.get("CAIXA_JSON", os.path.join(AQUI, "cena_na_caixa.json"))
objs = json.load(open(JS, encoding="utf-8"))
def qrot(q, v):
    x, y, z, w = q; u = np.array([x, y, z]); return 2*(v @ u)[:, None]*u + (w*w - u @ u)*v + 2*w*np.cross(u, v)
def classe(n):
    b = n.split("/")[-1]
    if "/MalhaViaria/Asfalto" in n or re.match(r".*/Bairro_Centro/Rua_", n): return "ASF"
    if "Sinaliz" in n: return None
    if "Calcada" in b or "Preenchimento_frestas" in b: return "CAL"
    if "Canteiros" in b or "Ilhas_rot" in b: return "CANT"
    if "lotes" in b.lower() or "Lotes_" in b: return "LOTE"
    if "Chao_grama" in b: return None
    if "/Bairro_Centro/" in n and re.search(r"/Bairro_Centro/(Predio|Torre|Terraco|Shop|PF_|Loja|Edificio|Galeria)", n): return "PRED"
    return None
cache = os.path.join(AQUI, f"_cache_{pref}.pkl")
if "--cache" in sys.argv and os.path.exists(cache): G = pickle.load(open(cache, "rb"))
else:
    G = {"ASF": [], "CAL": [], "CANT": [], "LOTE": [], "PRED": []}; ALT = {"CAL": []}; usados = {}
    for o in objs:
        c = classe(o["caminho"])
        if c is None: continue
        cx = o["caixa"]
        if cx[1] < X0 or cx[0] > X1 or cx[3] < Z0 or cx[2] > Z1: continue
        cam = os.path.join(A, o["malha"])
        if os.environ.get("USAR_NOVOS") and os.path.exists(os.path.join(AQUI, "novos", os.path.basename(cam))): cam = os.path.join(AQUI, "novos", os.path.basename(cam))
        try: m = MU.ler(cam)
        except Exception as e: print("falhou", o["malha"], e); continue
        if m["nv"] == 0: continue
        P = qrot(o["rot"], m["pos"] * np.array(o["esc"])) + np.array(o["pos"])
        if c == "PRED":
            from shapely.geometry import MultiPoint
            Q = P[(P[:, 1] < 3.0)]
            if len(Q) >= 3:
                h = MultiPoint(Q[:, [0, 2]]).convex_hull
                if h.area > 1.0: G["PRED"].append(h)
            continue
        n = 0
        for si, s in enumerate(m["subs"]):
            ind = m["idx"][s["firstByte"] // (2 if m["fmt"] == 0 else 4):][:s["indexCount"]] + s["baseVertex"]
            if not len(ind): continue
            T = P[ind.reshape(-1, 3)]; cc = T.mean(1)
            k = (cc[:, 0] > X0 - 3) & (cc[:, 0] < X1 + 3) & (cc[:, 2] > Z0 - 3) & (cc[:, 2] < Z1 + 3) & (cc[:, 1] < 1.0)
            nz = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); ln = np.linalg.norm(nz, axis=1) + 1e-12
            k &= np.abs(nz[:, 1]) > 0.9 * ln
            for t in T[k]:
                p = Polygon(t[:, [0, 2]])
                if p.area > 1e-5: G[c].append(p); n += 1
                if c == "CAL" and p.area > 1e-5: ALT["CAL"].append((t.mean(0)[0], t.mean(0)[2], t[:, 1].mean(), o["caminho"].split("/")[-1], si))
        usados[o["caminho"]] = (c, n)
    G = {k: (unary_union(v).buffer(0) if v else Polygon()) for k, v in G.items()}
    G["_usados"] = usados; G["_alt"] = ALT["CAL"]
    pickle.dump(G, open(cache, "wb"))
for k, (c, n) in sorted(G["_usados"].items()): print(f"  {c:5s} {n:7d}  {k}")
ASF, CAL, CANT, LOTE, PRED = G["ASF"], G["CAL"], G["CANT"], G["LOTE"], G["PRED"]
pA, pC, pK, pL, pP = map(prepared.prep, (ASF, CAL, CANT, LOTE, PRED))
print("áreas m²: ASF %.0f CAL %.0f CANT %.0f LOTE %.0f PRED %.0f" % (ASF.area, CAL.area, CANT.area, LOTE.area, PRED.area))
# borda do asfalto: anéis externos e internos
aneis = []
for g in (ASF.geoms if hasattr(ASF, "geoms") else [ASF]):
    aneis.append(g.exterior); aneis += list(g.interiors)
PASSO, FORA = 0.5, 0.35
pts = []
for r in aneis:
    L = r.length; n = max(2, int(L / PASSO))
    for i in range(n):
        d = i * L / n; p = r.interpolate(d); q = r.interpolate(min(L, d + 0.05)); q0 = r.interpolate(max(0, d - 0.05))
        tx, tz = q.x - q0.x, q.y - q0.y; ln = (tx*tx + tz*tz) ** 0.5
        if ln < 1e-9: continue
        nx, nz = tz / ln, -tx / ln
        a = Point(p.x + nx * FORA, p.y + nz * FORA)
        if pA.contains(a): nx, nz = -nx, -nz; a = Point(p.x + nx * FORA, p.y + nz * FORA)
        if not (X0 + 8 <= p.x <= X1 - 8 and Z0 + 8 <= p.y <= Z1 - 8): continue
        if pA.contains(a): continue              # bico/fresta entre dois asfaltos
        if pC.contains(a) or pC.contains(Point(p.x + nx * 0.8, p.y + nz * 0.8)): continue
        if pK.contains(a): continue
        oque = "lote" if pL.contains(a) else "predio" if pP.contains(a) else "nada/grama"
        pts.append((p.x, p.y, nx, nz, oque))
# agrupa
pts = np.array([(x, z, nx, nz) for x, z, nx, nz, _ in pts]) if pts else np.zeros((0, 4)); oq = [t[4] for t in pts] if False else None
lab = -np.ones(len(pts), int); cur = 0
if len(pts):
    from scipy.spatial import cKDTree
    tr = cKDTree(pts[:, :2])
    for i in range(len(pts)):
        if lab[i] >= 0: continue
        pilha = [i]; lab[i] = cur
        while pilha:
            j = pilha.pop()
            for k in tr.query_ball_point(pts[j, :2], 1.2):
                if lab[k] < 0: lab[k] = cur; pilha.append(k)
        cur += 1
trechos = []
for t in range(cur):
    S = pts[lab == t]
    comp = len(S) * PASSO
    if comp < 1.0: continue          # < 1 m: bico de guia/canto (fica listado à parte)
    nm = S[:, 2:].mean(0)
    oque = []
    for x, z, nx, nz in S:
        a = Point(x + nx * FORA, z + nz * FORA)
        oque.append("lote" if pL.contains(a) else "predio" if pP.contains(a) else "nada/grama")
    u, c = np.unique(oque, return_counts=True)
    trechos.append({"id": len(trechos) + 1, "x0": round(float(S[:, 0].min()), 2), "x1": round(float(S[:, 0].max()), 2), "z0": round(float(S[:, 1].min()), 2),
                    "z1": round(float(S[:, 1].max()), 2), "comprimento_m": comp, "lado_fora": [round(float(nm[0]), 2), round(float(nm[1]), 2)],
                    "ao_lado": dict(zip(u.tolist(), c.tolist()))})
trechos.sort(key=lambda t: -t["comprimento_m"])
for i, t in enumerate(trechos): t["id"] = i + 1
curtos = int(sum(1 for t in range(cur) if (lab == t).sum() * PASSO < 1.0))
print(f"TRECHOS SEM CALÇADA (≥ 1 m): {len(trechos)}  total {sum(t['comprimento_m'] for t in trechos):.1f} m  | pontinhos < 1 m: {curtos}")
for t in trechos: print("  ", t)
json.dump({"trechos": trechos, "curtos": curtos, "pontos": pts[:, :2].round(2).tolist()}, open(os.path.join(AQUI, f"trechos_{pref}.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
# planta
import matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
from matplotlib.patches import Polygon as MP
def desenha(ax, g, cor, z=1, a=1.0):
    for p in (g.geoms if hasattr(g, "geoms") else [g]):
        if p.is_empty: continue
        ax.add_patch(MP(np.array(p.exterior.coords), closed=True, fc=cor, ec="none", zorder=z, alpha=a))
        for h in p.interiors: ax.add_patch(MP(np.array(h.coords), closed=True, fc="#7a9", ec="none", zorder=z + 0.1))
def planta(x0, x1, z0, z1, out, rot=True):
    fig, ax = plt.subplots(figsize=(14, 14 * (z1 - z0) / (x1 - x0)), dpi=110); ax.set_facecolor("#7a9")
    desenha(ax, LOTE, "#bba", 1); desenha(ax, ASF, "#3a3a3a", 2); desenha(ax, CAL, "#d8c49a", 3); desenha(ax, CANT, "#5a5", 3); desenha(ax, PRED, "#8a6a8a", 4, 0.55)
    if len(pts): ax.plot(pts[:, 0], pts[:, 1], ".", color="red", ms=3, zorder=6)
    if rot:
        for t in trechos:
            if x0 <= t["x0"] <= x1 and z0 <= t["z0"] <= z1: ax.text((t["x0"] + t["x1"]) / 2, (t["z0"] + t["z1"]) / 2, str(t["id"]), color="yellow", fontsize=7, zorder=7, weight="bold")
    ax.set_xlim(x0, x1); ax.set_ylim(z0, z1); ax.set_aspect("equal"); ax.grid(True, lw=0.3)
    ax.set_title(f"{pref}: vermelho = beira de asfalto SEM calçada ({len(trechos)} trechos ≥ 1 m, {sum(t['comprimento_m'] for t in trechos):.0f} m)", fontsize=9)
    plt.savefig(out, bbox_inches="tight"); plt.close(fig); print(out)
os.makedirs(os.path.join(AQUI, "plots"), exist_ok=True)
planta(X0, X1, Z0, Z1, os.path.join(AQUI, "plots", f"{pref}_centro_geral.png"))
