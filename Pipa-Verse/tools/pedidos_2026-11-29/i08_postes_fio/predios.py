# I08b: o vão novo não pode passar por prédio (a regra do T12 não olha prédio; os geradores da rede olhavam).
# Pegadas e alturas dos objetos da cena (tools/energia/cidade/cena_objs.json, mesmo filtro do rede_nova.py): o cabo mais baixo
# (telecom 5,9 m da base, flecha 0,02·L) tem de passar ≥ 0,3 m acima do topo de tudo que a reta do vão cruza (folga 0,3 m em planta).
import json, re, math
from shapely.geometry import Polygon, LineString
from shapely.strtree import STRtree
O = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/energia/cidade/cena_objs.json", encoding="utf-8"))
NAO = re.compile(r"poste|fio|ramal|arvore|tree|veg|chao|terreno|grama|morro|floresta|planta|vaso|banco|lixeira|placa|pedra|arbusto|palmeira|muro|cerca|grade|canteiro|piso|degrau|escada|calcada|meio_fio|guia|lago|agua|deck|trilha|ponte|passarela|rua|asfalto|rampa|viaduto|laje_chao|cabo|luz|lampada|semaforo", re.I)
PEC = []
for o in O:
    if not o["c"] or o["c"].startswith(("carro_", "Digo", "Fundo_lago", "MalhaViaria")): continue
    if o["y1"] - o["y0"] < 2.5 or NAO.search(o["n"]) or NAO.search(o["c"]): continue
    p = Polygon(o["pe"]).buffer(0)
    if p.area < 1.0: continue
    PEC.append((p, o["y1"], o["n"], o["c"]))
_T = STRtree([p for p, *_ in PEC])
def predio_no_vao(a, b, z_tel2=5.9, flecha=0.02):
    """a, b = (x, y, z_base). None se livre; senão 'prédio <nome> (topo y1, cabo z)'"""
    s = LineString([a[:2], b[:2]]); L = math.dist(a, b)
    for i in _T.query(s.buffer(0.3)):
        p, top, n, c = PEC[int(i)]
        x = p.intersection(s.buffer(0.3))
        if x.is_empty: continue
        from shapely.geometry import Point
        cs = [c_ for g in getattr(x, "geoms", [x]) for c_ in (g.exterior.coords if hasattr(g, "exterior") else g.coords)]
        zs = []
        for q in cs:
            t = s.project(Point(q)) / max(s.length, 1e-6)
            zs.append(a[2] + (b[2] - a[2]) * t + z_tel2 - 4 * flecha * L * t * (1 - t))
        z = min(zs)
        if top > z - 0.3: return f"passa por {c}/{n} (topo {top:.1f} m, cabo {z:.1f} m)"
    return None
