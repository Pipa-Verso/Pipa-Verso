# [19/10/2026] Distribui os prédios limpos (limpeza.json, metros, pé-centro na origem, frente = +Z do Unity) nos lotes dos
# Predio_Q* do Centro (predios_q.json + predios_q_frente.json). Um prédio novo pode ocupar vários lotes VIZINHOS da mesma
# quadra; a frente fica rente à frente do lote, virada para a rua. Nunca encosta em lote protegido (lojas com interior,
# Q21_115 modificado, desligados, Q15_044 das lojas de bike/skate) nem em outro prédio novo. Todo lote antigo tocado
# pelo novo sai. Escolha gulosa: maiores primeiro, menor sobra de lote. Saída: distribuicao.json + DISTRIBUICAO.png.
import json, os, math
from shapely.geometry import box, Polygon
from shapely.affinity import rotate, translate
from shapely.ops import unary_union
D = os.path.dirname(os.path.abspath(__file__))
Q = json.load(open(os.path.join(D, "predios_q.json"), encoding="utf8"))
FR = json.load(open(os.path.join(D, "predios_q_frente.json"), encoding="utf8"))
LIMP = json.load(open(os.path.join(D, "limpeza.json"), encoding="utf8"))
FORA = {"158_hotel_guarani_asuncion", "163_commercial_building", "0_free_atlanta_corperate_office_building", "predio_residencial_a_beira-mar"}
PROT = {"Predio_Q21_045", "Predio_Q4_018", "Predio_Q9_013", "Predio_Q4_015", "Predio_Q7_024", "Predio_Q21_115", "Predio_Q15_044"}
lotes = {}
for x in Q:
    if "Bairro_Centro/" not in x["caminho"]: continue
    r = box(x["min"][0], x["min"][2], x["max"][0], x["max"][2])
    prot = x["nome"] in PROT or not x["ativo"]
    lotes[x["nome"]] = {"r": r, "quadra": x["nome"].split("_")[1], "prot": prot, "f": FR.get(x["nome"], [0, -1])}
protegido = unary_union([l["r"] for l in lotes.values() if l["prot"]])
modelos = sorted([(n, v) for n, v in LIMP.items() if n not in FORA and "erro" not in v], key=lambda t: -t[1]["larg"] * t[1]["prof"])
usados = []; tirados = set(); plano = []; sem_lugar = []

def pegada(m, f, ancora_frente, lado, desliz):
    """Retângulo do prédio: frente (+Z local) virada para f, encostado na linha de frente; desliz ao longo da rua."""
    w, p = m["larg"], m["prof"]
    ang = math.degrees(math.atan2(f[0], f[1]))      # giro Y do Unity: +Z local → f
    fx, fz = f; sx, sz = fz, -fx                     # lado (direita da rua olhando o prédio)
    cx = ancora_frente[0] - fx * p / 2 + sx * desliz
    cz = ancora_frente[1] - fz * p / 2 + sz * desliz
    r = rotate(box(-w / 2, -p / 2, w / 2, p / 2), -ang, origin=(0, 0))
    return translate(r, cx, cz), (cx, cz), ang

for n, m in modelos:
    melhor = None
    for ln, l in lotes.items():
        if l["prot"] or ln in tirados: continue
        f = l["f"]; r = l["r"]; c = r.centroid
        ext = (r.bounds[2] - r.bounds[0]) / 2 if f[0] != 0 else (r.bounds[3] - r.bounds[1]) / 2
        frente = (c.x + f[0] * ext, c.y + f[1] * ext)
        livres = unary_union([o["r"] for k, o in lotes.items() if o["quadra"] == l["quadra"] and not o["prot"] and k not in tirados])
        meia_lado = ((r.bounds[3] - r.bounds[1]) if f[0] != 0 else (r.bounds[2] - r.bounds[0])) / 2
        w = m["larg"]
        for desliz in (0.0, meia_lado - w / 2, -(meia_lado - w / 2)):
            pg, cen, ang = pegada(m, f, frente, None, desliz)
            if pg.intersection(protegido).area > 0.5 or any(pg.intersection(u).area > 0.5 for u in usados): continue
            cob = pg.intersection(livres).area / pg.area
            if cob < 0.85: continue
            tocados = [k for k, o in lotes.items() if not o["prot"] and k not in tirados and o["r"].intersection(pg).area > 1.0]
            sobra = sum(lotes[k]["r"].area for k in tocados) - pg.area
            if melhor is None or sobra < melhor[0]:
                melhor = (sobra, pg, cen, ang, tocados, ln)
    if melhor is None: sem_lugar.append(n); continue
    sobra, pg, cen, ang, tocados, ln = melhor
    usados.append(pg.buffer(0.8)); tirados.update(tocados)
    plano.append({"modelo": n, "x": round(cen[0], 2), "z": round(cen[1], 2), "giro": round(ang, 1), "lotes": tocados,
                  "larg": m["larg"], "prof": m["prof"], "alt": m["alt"], "sobra_m2": round(sobra, 1)})
ficam = [k for k, l in lotes.items() if not l["prot"] and k not in tirados]
json.dump({"plano": plano, "sem_lugar": sem_lugar, "lotes_antigos_que_ficam": ficam, "protegidos": sorted(k for k, l in lotes.items() if l["prot"])},
          open(os.path.join(D, "distribuicao.json"), "w", encoding="utf8"), ensure_ascii=False, indent=1)
print(f"colocados {len(plano)}, sem lugar {len(sem_lugar)}: {sem_lugar}")
print(f"lotes antigos tirados {len(tirados)}, antigos que ficam {len(ficam)}, protegidos {sum(l['prot'] for l in lotes.values())}")

# planta de conferência
from PIL import Image, ImageDraw, ImageFont
xs = [l["r"].bounds for l in lotes.values()]
x0, z0, x1, z1 = min(b[0] for b in xs) - 10, min(b[1] for b in xs) - 10, max(b[2] for b in xs) + 10, max(b[3] for b in xs) + 10
E = 4; img = Image.new("RGB", (int((x1 - x0) * E), int((z1 - z0) * E)), "white"); dr = ImageDraw.Draw(img)
P = lambda g: [((x - x0) * E, (z1 - z) * E) for x, z in g.exterior.coords]
fo = ImageFont.truetype("arial.ttf", 13)
for k, l in lotes.items():
    cor = (255, 200, 200) if l["prot"] else ((235, 235, 235) if k in tirados else (180, 180, 180))
    dr.polygon(P(l["r"]), fill=cor, outline=(120, 120, 120))
for p in plano:
    pg, _, _ = pegada(p, [math.sin(math.radians(p["giro"])), math.cos(math.radians(p["giro"]))], (0, 0), None, 0)
    pg = translate(rotate(box(-p["larg"] / 2, -p["prof"] / 2, p["larg"] / 2, p["prof"] / 2), -p["giro"], origin=(0, 0)), p["x"], p["z"])
    dr.polygon(P(pg), fill=(120, 170, 230), outline=(20, 60, 140))
    fx, fz = math.sin(math.radians(p["giro"])), math.cos(math.radians(p["giro"]))
    a = ((p["x"] - x0) * E, (z1 - p["z"]) * E); b = ((p["x"] + fx * p["prof"] / 2 - x0) * E, (z1 - p["z"] - fz * p["prof"] / 2) * E)
    dr.line([a, b], fill=(200, 0, 0), width=3)
    dr.text((a[0] - 12, a[1] - 7), p["modelo"].split("_")[0], fill="black", font=fo)
img.save(os.path.join(D, "DISTRIBUICAO.png"))
