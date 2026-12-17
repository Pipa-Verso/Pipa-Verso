# Item 9 (01/12) — SÓ LEITURA. Lê as malhas de faixa de pedestre que estão LIGADAS na cena (cena_faixas.json),
# separa as listras (ilhas), junta em faixas e mede cada faixa contra o eixo real da rua (trafego_rede.json):
#   - ângulo entre as listras e a rua (listra certa = paralela ao eixo da rua; faixa certa = de calçada a calçada)
#   - distância do centro da faixa ao eixo da rua
#   - se a faixa velha (Bairro_*) coincide com uma faixa do gerador atual (R1) ou fica sozinha (duplicada/fora do lugar)
import json, math, os, sys, re
import numpy as np
from shapely.geometry import Polygon, LineString, Point, MultiPoint
from shapely.ops import unary_union
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t09_t10_rua")
import malha_unity as MU

AQUI = os.path.dirname(os.path.abspath(__file__))
ASSET = {
    "R1_MalhaViaria_Sinalizacao_branca": r"MalhaViaria\LN_R1\R1_MalhaViaria_Sinalizacao_branca.asset",
    "Bairro_Arena_Mobiliario_Faixas_pedestre": r"Recortes\Bairro_Arena_Mobiliario_Faixas_pedestre.asset",
    "Bairro_Centro_Faixas_pedestre_001": r"Recortes\Bairro_Centro_Faixas_pedestre_001.asset",
    "Bairro_Parque_Faixas_pedestres": r"Recortes\Bairro_Parque_Faixas_pedestres.asset",
    "Bairro_Praca_Sinalizacao_horizontal": r"Recortes\Bairro_Praca_Sinalizacao_horizontal.asset",
}
RAIZ = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\ReeloCity"
objs = json.load(open(os.path.join(AQUI, "cena_faixas.json"), encoding="utf-8"))
rede = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\malha\unity\trafego_rede.json", encoding="utf-8"))
VIAS = [(v["nome"], v["classe"], float(v["larg"]), LineString(v["pts"])) for v in rede["vias"]]

def qrot(q, v):
    x, y, z, w = q; u = np.array([x, y, z]); v = np.asarray(v, float)
    return 2*np.dot(u, v)*u + (w*w - np.dot(u, u))*v + 2*w*np.cross(u, v)

def listras(nome, ob):
    try: m = MU.ler(os.path.join(RAIZ, ASSET[nome]))
    except ZeroDivisionError: return []          # malha vazia (0 vértices)
    pos = m["pos"] * np.array(ob["esc"])
    pos = np.array([qrot(ob["rot"], p) for p in pos]) + np.array(ob["pos"])
    out = []
    for s in m["subs"]:
        ind = m["idx"][s["firstByte"] // (2 if m["fmt"] == 0 else 4):][:s["indexCount"]] + s["baseVertex"]
        tris = ind.reshape(-1, 3)
        for comp in MU.ilhas(pos, tris):
            pts = pos[np.unique(tris[comp].ravel())]
            xz = MultiPoint([(p[0], p[2]) for p in pts])
            r = xz.minimum_rotated_rectangle
            if r.geom_type != "Polygon": continue
            c = list(r.exterior.coords)[:4]
            e1 = (c[1][0] - c[0][0], c[1][1] - c[0][1]); e2 = (c[2][0] - c[1][0], c[2][1] - c[1][1])
            l1, l2 = math.hypot(*e1), math.hypot(*e2)
            comp_, larg = (l1, l2) if l1 >= l2 else (l2, l1)
            eixo = e1 if l1 >= l2 else e2; L = math.hypot(*eixo) or 1
            out.append({"c": (r.centroid.x, r.centroid.y), "y": float(pts[:, 1].mean()), "comp": comp_, "larg": larg,
                        "dir": (eixo[0] / L, eixo[1] / L), "area": r.area})
    return out

def eh_listra(l):   # listra de zebra: 0,3–0,6 m de largura, 2,5–6 m de comprimento
    return 0.25 <= l["larg"] <= 0.65 and 2.0 <= l["comp"] <= 6.5

def agrupar(ls):
    """Listras vizinhas (centros a < 1,6 m, mesma direção) formam uma faixa."""
    n = len(ls); pai = list(range(n))
    def ach(a):
        while pai[a] != a: pai[a] = pai[pai[a]]; a = pai[a]
        return a
    C = np.array([l["c"] for l in ls]) if ls else np.zeros((0, 2))
    for i in range(n):
        d = np.hypot(C[:, 0] - C[i, 0], C[:, 1] - C[i, 1])
        for k in np.where((d < 1.6) & (d > 0))[0]:
            if abs(ls[i]["dir"][0] * ls[k]["dir"][0] + ls[i]["dir"][1] * ls[k]["dir"][1]) > 0.95: pai[ach(k)] = ach(i)
    g = {}
    for i in range(n): g.setdefault(ach(i), []).append(ls[i])
    return list(g.values())

def medir(grupo):
    C = np.array([l["c"] for l in grupo]); c = C.mean(0)
    dx = np.mean([l["dir"][0] if l["dir"][0] * grupo[0]["dir"][0] + l["dir"][1] * grupo[0]["dir"][1] >= 0 else -l["dir"][0] for l in grupo])
    dy = np.mean([l["dir"][1] if l["dir"][0] * grupo[0]["dir"][0] + l["dir"][1] * grupo[0]["dir"][1] >= 0 else -l["dir"][1] for l in grupo])
    L = math.hypot(dx, dy) or 1; d = (dx / L, dy / L)
    # largura total atravessada (do primeiro ao último centro de listra, + 1 listra)
    nrm = (-d[1], d[0]); proj = C @ np.array(nrm); vao = float(proj.max() - proj.min()) + np.mean([l["larg"] for l in grupo])
    # rua mais próxima e direção real dela ali
    melhor = None
    for nome, cl, w, ln in VIAS:
        dist = ln.distance(Point(c))
        if melhor is None or dist < melhor[0]: melhor = (dist, nome, cl, w, ln)
    dist, nome, cl, w, ln = melhor
    t = ln.project(Point(c)); a = ln.interpolate(max(0, t - 2)); b = ln.interpolate(min(ln.length, t + 2))
    tx, ty = b.x - a.x, b.y - a.y; T = math.hypot(tx, ty) or 1
    ang = math.degrees(math.acos(min(1.0, abs(d[0] * tx / T + d[1] * ty / T))))
    return {"c": (round(float(c[0]), 2), round(float(c[1]), 2)), "listras": len(grupo), "dir": (round(d[0], 3), round(d[1], 3)),
            "atravessa_m": round(vao, 2), "rua": nome, "classe": cl, "larg_rua": w, "dist_eixo": round(dist, 2), "ang_rua": round(ang, 1)}

res = {}; R1 = []
log = open(os.path.join(AQUI, "medir_faixas.txt"), "w", encoding="utf-8")
def pr(*a): print(*a); print(*a, file=log)
for ob in objs:
    nome = ob["malha"]
    ls = listras(nome, ob); zs = [l for l in ls if eh_listra(l)]
    gs = [medir(g) for g in agrupar(zs) if len(g) >= 3]      # 1 listra solta = linha de retenção, não zebra
    if not nome.startswith("R1"):
        import collections
        cnt = collections.Counter((round(l["comp"], 1), round(l["larg"], 1)) for l in ls)
        pr("   tamanhos das ilhas (comp x larg m: quantas):", dict(cnt.most_common(12)))
    res[nome] = gs
    pr("\n== %s  (%s)  ilhas=%d  listras de zebra=%d  faixas=%d" % (nome, ob["caminho"], len(ls), len(zs), len(gs)))
    if nome.startswith("R1"): R1 = gs
# faixas velhas x faixas do gerador atual
r1c = np.array([g["c"] for g in R1]) if R1 else np.zeros((0, 2))
for nome, gs in res.items():
    if nome.startswith("R1"): continue
    pr("\n### %s — cada faixa velha: centro, listras, ângulo com a rua, distância ao eixo, faixa R1 mais perto" % nome)
    for g in sorted(gs, key=lambda g: -g["ang_rua"]):
        dmin = float(np.min(np.hypot(r1c[:, 0] - g["c"][0], r1c[:, 1] - g["c"][1]))) if len(r1c) else -1
        g["dist_r1"] = round(dmin, 1)
        pr("  (%.1f, %.1f) listras=%2d atravessa=%.1f m | ang_rua=%5.1f° | rua=%s (%s, %.0f m) eixo a %.1f m | R1 mais perto a %.1f m"
           % (g["c"][0], g["c"][1], g["listras"], g["atravessa_m"], g["ang_rua"], g["rua"], g["classe"], g["larg_rua"], g["dist_eixo"], dmin))
pr("\n### R1 (gerador atual) — faixas tortas (> 3° com a rua) ou curtas (não vão de calçada a calçada)")
for g in sorted(R1, key=lambda g: -g["ang_rua"]):
    curta = g["atravessa_m"] < g["larg_rua"] - 1.5
    if g["ang_rua"] > 3 or (curta and g["dist_eixo"] < 6):
        pr("  (%.1f, %.1f) listras=%2d atravessa=%.1f m | ang_rua=%5.1f° | rua=%s (%s, %.0f m) eixo a %.1f m%s"
           % (g["c"][0], g["c"][1], g["listras"], g["atravessa_m"], g["ang_rua"], g["rua"], g["classe"], g["larg_rua"], g["dist_eixo"], "  CURTA" if curta else ""))
pr("\nresumo R1: faixas=%d | >3°=%d | >10°=%d | >20°=%d" % (len(R1), sum(g["ang_rua"] > 3 for g in R1), sum(g["ang_rua"] > 10 for g in R1), sum(g["ang_rua"] > 20 for g in R1)))
for nome, gs in res.items():
    if nome.startswith("R1"): continue
    pr("resumo %s: faixas=%d | sem faixa R1 a < 3 m (duplicata fora do lugar)=%d | >3° com a rua=%d" % (nome, len(gs), sum(g.get("dist_r1", 0) > 3 for g in gs), sum(g["ang_rua"] > 3 for g in gs)))
json.dump(res, open(os.path.join(AQUI, "medir_faixas.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
log.close()
