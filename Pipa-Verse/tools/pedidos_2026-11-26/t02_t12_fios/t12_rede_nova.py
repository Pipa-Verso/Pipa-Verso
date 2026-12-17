# [26/11/2026 T12] CÓPIA CORRIGIDA de tools/energia/cidade/rede_nova.py — regra de ligação de t12_regra.py em TODOS os passos:
#   linha (postes seguidos da mesma rua), esquinas (antes 172-184), ilhas (antes 226-257) e ramais (antes 196-223).
#   Antes: poste mais perto, só recusando prédio. Agora: nunca por dentro da rua / em diagonal, mesmo lado, mesmo nível, cabo ≥ 4,5 m.
#   Grava rede_nova_T12.json NESTA pasta (não sobrescreve a rede de hoje). z das bases: poste de hoje a ≤ 3 m (quadros_postes.json,
#   raio no Blender) ou o terreno (altura_grade.npz); o z definitivo continua vindo do raio do gerar_rede_blender.py (etapa_postes).
# [19/10/2026] Rede elétrica da Reelo City — PROPOSTA (só planta, nada muda no Blender/Unity).
# Entradas: tools/malha/malha.json (ruas aprovadas e integradas), cena_objs.json / cena_energia.json / fios_hoje.json
# (lidos da cena salva ReeloCity.unity por ler_cena.py e ler_cena2.py).
# Padrão (concessionárias BR, ABNT NBR 15688 / NBR 5410 e normas de distribuição tipo CEMIG ND-2.1, Enel/Light):
#   LT 138 kV em torres metálicas treliçadas -> Subestação 138/13,8 kV -> 4 alimentadores 13,8 kV (primária, 3 fases na cruzeta)
#   -> transformadores de poste 75/112,5 kVA -> rede secundária BT multiplexada 127/220 V -> ramal de ligação (≤ 30 m) em cada casa.
#   Poste de concreto DT 11–12 m (MT) e 9–10 m (só BT), vão 30–40 m; luminária LED no mesmo poste; fibra/telefone 1,5 m abaixo da BT.
# Saída: rede_nova.json + estatísticas (desenho em plantas.py)
import json, math, os, re
from collections import defaultdict
import numpy as np
from shapely.geometry import Polygon, Point, LineString, MultiPolygon
from shapely.ops import unary_union, nearest_points
from shapely.strtree import STRtree

AQUI = r"D:/Pipa Verse/Pipa-Verse/tools/energia/cidade"; SAIDA_T12 = os.path.dirname(os.path.abspath(__file__))
import sys; sys.path.insert(0, SAIDA_T12)
from t12_regra import motivo_vao, motivo_ramal, terreno
_QZ = [q["p"] for q in json.load(open(os.path.join(AQUI, "quadros_postes.json")))]
_QXY = np.array([[q[0], q[1]] for q in _QZ])
def z_base(x, y):
    d = np.hypot(_QXY[:, 0] - x, _QXY[:, 1] - y); j = int(np.argmin(d))
    if d[j] <= 3.0: return float(_QZ[j][2])
    tz = terreno(x, y); return tz if tz > -1e8 else 0.15
def B3(i): return (postes[i]["x"], postes[i]["y"], postes[i].setdefault("z", z_base(postes[i]["x"], postes[i]["y"])))
J = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/malha/malha.json", encoding="utf-8"))
VAO = 35.0          # vão máximo entre postes (m)
RAMAL_MAX = 30.0    # ramal de ligação máximo (m)
CASAS_TRAFO = 40    # casas por transformador (≈ 2 kVA diversificado por casa -> 75–112,5 kVA)
BT_RAIO = 160.0     # alcance do circuito BT a partir do trafo (m, queda de tensão)
SE = (810.0, 610.0)                        # Subestação Reelo: ao norte da Perimetral, atrás do Parque (60 x 44 m, desnível 2,7 m; a leste o terreno acaba em x 1100)
LT_ENTRADA = [(1092.0, 746.0), (1010.0, 706.0), (930.0, 668.0), (870.0, 640.0)]   # torres descendo o morro do nordeste (borda do mapa -> subestação)

def malha_pol(chaves):
    ps = []
    for k in chaves:
        v, t = J[k]["v"], J[k]["t"]
        for tri in t:
            p = Polygon([(v[a][0], v[a][1]) for a in tri])
            if p.area > 1e-4: ps.append(p)
    return unary_union(ps).buffer(0.05).buffer(-0.05)
ASF = malha_pol([k for k in J if k.startswith("Asfalto")])
CAL = malha_pol([k for k in J if k.startswith("Calcada")])
CANT = malha_pol(["Canteiros_centrais"])
print("asfalto", round(ASF.area), "m²; calçada", round(CAL.area), "m²")

# ---------- prédios (pegadas lidas da cena) ----------
O = json.load(open(os.path.join(AQUI, "cena_objs.json"), encoding="utf-8"))
NAO = re.compile(r"poste|fio|ramal|arvore|tree|veg|chao|terreno|grama|morro|floresta|planta|vaso|banco|lixeira|placa|pedra|arbusto|palmeira|muro|cerca|grade|canteiro|piso|degrau|escada|calcada|meio_fio|guia|lago|agua|deck|trilha|ponte|passarela", re.I)
pecas = []
for o in O:
    if not o["c"] or o["c"].startswith(("carro_", "Digo", "Fundo_lago", "MalhaViaria")): continue
    if o["y1"] - o["y0"] < 2.5 or NAO.search(o["n"]) or NAO.search(o["c"]): continue
    p = Polygon(o["pe"]).buffer(0)
    if not (6 < p.area < 4000): continue
    mr = p.minimum_rotated_rectangle; xs_ = list(mr.exterior.coords)
    l1, l2 = math.dist(xs_[0], xs_[1]), math.dist(xs_[1], xs_[2])
    if (min(l1, l2) < 1.5 and o["y1"] - o["y0"] < 5) or max(l1, l2) > 120: continue   # parede fina alta também barra o fio
    pecas.append((p, o["y1"] - o["y0"], o["c"]))
pred = unary_union([p for p, _, _ in pecas])
predios = [g for g in (pred.geoms if hasattr(pred, "geoms") else [pred]) if g.area >= 15]
alt = []
arv = STRtree([p for p, _, _ in pecas])
for g in predios:
    hs = [pecas[i][1] for i in arv.query(g) if pecas[i][0].intersects(g)]
    alt.append(max(hs) if hs else 3)
print(len(predios), "prédios (pegadas unidas)")
PRED = unary_union(predios)

# ---------- rede existente ----------
P = json.load(open(os.path.join(AQUI, "cena_energia.json"), encoding="utf-8"))
F = json.load(open(os.path.join(AQUI, "fios_hoje.json"), encoding="utf-8"))
def tipo_poste(p):
    n, c = p["nome"], p["caminho"]
    if n.startswith("PosteEnergia_LN") or ("Vila_Rua" in c and re.match(r"Poste", n)): return "energia"
    if re.match(r"(Poste|OF_poste|Praca_redonda_poste)", n): return "luz"
    return None
existentes = [dict(p, tipo=tipo_poste(p)) for p in P if tipo_poste(p)]
fios_pts = [(v[0], v[1]) for f in F for v in f["v"][::6]]
area_servida = unary_union([Point(x, y).buffer(RAMAL_MAX) for x, y in fios_pts[::3]]) if fios_pts else Polygon()

# ---------- vãos reprovados na conferência 3D do Blender (prédio no caminho / cabo baixo): não usar de novo ----------
_arqp = os.path.join(AQUI, "vaos_proibidos.json")
PROIB = [LineString(p).buffer(2.5) for p in (json.load(open(_arqp)) if os.path.exists(_arqp) else [])]
def proibido(a, b):
    s_ = LineString([a, b])
    return any(p.contains(s_) for p in PROIB)
# ---------- obstáculos nas calçadas (árvores, postes de luz, placas, semáforos, bancos, lixeiras...) ----------
from shapely.prepared import prep
_CAL5 = prep(CAL.buffer(0.5))
obs = []
for o in O:
    if not o["c"] or o["c"].startswith(("carro_", "Digo", "Fundo_lago")): continue
    if o["y1"] - o["y0"] < 0.4 or re.search(r"chao|terreno|grama|calcada|asfalto|piso|meio_fio|guia|faixa|sinaliz|lago", o["n"] + o["c"], re.I): continue
    p = Polygon(o["pe"]).buffer(0)
    if 0 < p.area < 30 and _CAL5.intersects(p): obs.append(p)
for x, y in J["_arvores"]: obs.append(Point(x, y).buffer(0.4))
for sn in J["_sinais"]: obs.append(Point(*sn["pos"]).buffer(0.15))
for x, y in J["_semaforos"]: obs.append(Point(x, y).buffer(0.2))
for p in P:
    if p["ativo"]: obs.append(Point(p["x"], p["z"]).buffer(0.25))
from shapely.prepared import prep
OBST = unary_union(obs); print(len(obs), "obstáculos nas calçadas")
_ASF3 = prep(ASF.buffer(0.3)); _PRED8 = prep(PRED.buffer(0.8)); _OBST1 = prep(OBST.buffer(1.0)); _ASF = prep(ASF); _CANT = prep(CANT); _PREDp = prep(PRED)
def livre(px, py):
    q = Point(px, py)
    return not _ASF3.contains(q) and not _PRED8.contains(q) and not _OBST1.contains(q)
def ajustar(px, py, tx, ty):
    for d in (0, 0.8, -0.8, 1.6, -1.6, 2.4, -2.4, 3.2, -3.2, 4.0, -4.0):
        if livre(px + tx * d, py + ty * d): return px + tx * d, py + ty * d
    return None
# ---------- postes novos ao longo dos eixos ----------
def meia_largura(x, y, nx, ny, lado):
    """distância do eixo até a borda do asfalto andando na normal (lado = +1/-1); None se não acha"""
    dentro = False
    for k in range(1, 120):
        d = k * 0.25; q = Point(x + lado * nx * d, y + lado * ny * d)
        if _ASF.contains(q): dentro = True
        elif dentro or d > 3: return d
    return None
def amostrar(pts, passo):
    L = LineString(pts); n = max(1, int(math.ceil(L.length / passo)))
    return L, [L.interpolate(i * L.length / n) for i in range(n + 1)]
postes, vaos = [], []           # poste: x,y,classe,linha ; vao: i,j,tipo
def novo_poste(x, y, cls, linha, canteiro=False):
    for i, q in enumerate(postes):
        if (q["x"] - x) ** 2 + (q["y"] - y) ** 2 < 5.0 ** 2: return i
    postes.append({"x": round(x, 2), "y": round(y, 2), "cls": cls, "linha": linha, "canteiro": canteiro, "carga": 0, "trafo": False}); return len(postes) - 1
def lado_casas(L, nx_ny_amostras):
    soma = {1: 0.0, -1: 0.0}
    for (x, y, nx, ny) in nx_ny_amostras:
        for lado in (1, -1):
            faixa = LineString([(x + lado * nx * 4, y + lado * ny * 4), (x + lado * nx * 30, y + lado * ny * 30)])
            if faixa.intersects(PRED): soma[lado] += 1
    return 1 if soma[1] >= soma[-1] else -1
linhas = []
for ei, e in enumerate(J["_eixos"]):
    pts = [tuple(p) for p in e["pts"]]
    if len(pts) < 2: continue
    L, amostras = amostrar(pts, 2.0)                                   # candidatos a cada 2 m de eixo
    if L.length < 12: continue
    normais = []
    for q in amostras:
        d = L.project(q); a = L.interpolate(max(0, d - 1)); b = L.interpolate(min(L.length, d + 1))
        tx, ty = b.x - a.x, b.y - a.y; n = math.hypot(tx, ty) or 1; normais.append((q.x, q.y, -ty / n, tx / n))
    no_canteiro = sum(_CANT.contains(Point(x, y)) for x, y, _, _ in normais[::4]) > len(normais[::4]) * 0.4
    lados = []
    if no_canteiro: lados.append(("canteiro", 0))                      # avenida com canteiro: MT + luz dupla no meio
    if e["classe"] == "avenida" and not no_canteiro: lados.append(("lado", lado_casas(L, normais[::8])))
    if e["classe"] != "avenida" or no_canteiro:
        lados.append(("lado", lado_casas(L, normais[::8])))             # BT do lado das casas
    for tipo, lado in lados:
        cand = []
        for (x, y, nx, ny) in normais:
            if tipo == "canteiro":
                q = Point(x, y)
                if not _CANT.contains(q): cand.append(None); continue  # cruzamento: canteiro abre
                cand.append((x, y) if not _OBST1.contains(q) else None)
            else:
                d = meia_largura(x, y, nx, ny, lado)
                if d is None: cand.append(None); continue
                px, py = x + lado * nx * (d + 0.5), y + lado * ny * (d + 0.5)
                cand.append((px, py) if livre(px, py) else None)
        # do primeiro livre, salta sempre para o livre mais longe a ≤ VAO com vão que não passa por prédio;
        # sem nenhum a ≤ VAO (cruzamento largo) a linha recomeça no próximo livre (as esquinas se ligam depois)
        idx = [k for k, c in enumerate(cand) if c]
        if not idx: continue
        seq = [novo_poste(*cand[idx[0]], e["classe"], ei, canteiro=(tipo == "canteiro"))]; atual = idx[0]; trecho = [seq[0]]
        while True:
            prox = None
            for k in reversed([k for k in idx if atual < k <= atual + int((VAO + 6) / 2.0)]):   # pelo eixo (anel fechado não pula para o fim)
                if math.dist(cand[k], cand[atual]) <= VAO and not _PREDp.intersects(LineString([cand[atual], cand[k]])) and not proibido(cand[atual], cand[k])                         and motivo_vao((*cand[atual], z_base(*cand[atual])), (*cand[k], z_base(*cand[k])), "linha", ei) is None: prox = k; break   # T12
            if prox is None:
                linhas.append(trecho)
                resto = [k for k in idx if k > atual + 1]
                if not resto: break
                atual = resto[0]; i = novo_poste(*cand[atual], e["classe"], ei, canteiro=(tipo == "canteiro")); trecho = [i]; continue
            i = novo_poste(*cand[prox], e["classe"], ei, canteiro=(tipo == "canteiro"))
            if i != trecho[-1]: vaos.append([trecho[-1], i, "BT"]); trecho.append(i)
            atual = prox
# liga as pontas das linhas entre si (esquinas / travessias), vão ≤ 40 m
XY = np.array([[p["x"], p["y"]] for p in postes])
ja = {(min(a, b), max(a, b)) for a, b, _ in vaos}
for seq in linhas:
    for ponta in (seq[:1] + seq[-1:]):
        d = np.hypot(XY[:, 0] - XY[ponta, 0], XY[:, 1] - XY[ponta, 1])
        for j in np.argsort(d)[1:6]:
            if d[j] > 40: break
            k = (min(ponta, j), max(ponta, j))
            if k in ja or j in seq: continue
            seg = LineString([XY[ponta], XY[j]])
            if seg.crosses(PRED) or seg.within(PRED) or proibido(XY[ponta], XY[j]): continue
            if motivo_vao(B3(int(ponta)), B3(int(j)), "esquina") is not None: continue      # T12: esquina não atravessa rua nem muda de nível
            vaos.append([int(ponta), int(j), "BT"]); ja.add(k); break
grau = Counter_ = defaultdict(int)
for a, b, _ in vaos: grau[a] += 1; grau[b] += 1
fica = [i for i in range(len(postes)) if grau[i] > 0]; novo = {i: k for k, i in enumerate(fica)}
print("postes soltos removidos:", len(postes) - len(fica))
postes = [postes[i] for i in fica]; vaos = [[novo[a], novo[b], t] for a, b, t in vaos]
XY = np.array([[p["x"], p["y"]] for p in postes])
print(len(postes), "postes novos,", len(vaos), "vãos")

# ---------- consumidores e ramais ----------
CAL_LIVRE = CAL.difference(PRED.buffer(0.8))
arvp = STRtree([Point(p["x"], p["y"]) for p in postes])
ramais, sem_rede, grandes, intermediarios, subterraneos = [], [], [], [], []
for g, h in zip(predios, alt):
    if g.intersects(area_servida) and area_servida.contains(g.centroid): continue      # Vila / Laje Nova já ligadas
    grande = g.area > 700 or h > 16
    perto = [i for i in arvp.query(g.buffer(RAMAL_MAX))]
    melhor = None
    for i in perto:
        q = Point(postes[i]["x"], postes[i]["y"]); a, b = nearest_points(q, g.exterior); d = q.distance(b)
        if d <= RAMAL_MAX and (melhor is None or d < melhor[0]) and motivo_ramal(B3(i), (b.x, b.y, z_base(b.x, b.y)), travessia_ok=False) is None: melhor = (d, i, (b.x, b.y))   # T12: mesmo lado
    if melhor is None:                                                                               # T12: travessia reta até a casa da frente
        for i in perto:
            q = Point(postes[i]["x"], postes[i]["y"]); a, b = nearest_points(q, g.exterior); d = q.distance(b)
            if d <= RAMAL_MAX and (melhor is None or d < melhor[0]) and motivo_ramal(B3(i), (b.x, b.y, z_base(b.x, b.y)), travessia_ok=True) is None: melhor = (d, i, (b.x, b.y))
    if melhor is None:
        q_cal, _ = nearest_points(CAL_LIVRE, g)
        dq = q_cal.distance(g)
        if dq <= 25:
            dd = np.hypot(XY[:, 0] - q_cal.x, XY[:, 1] - q_cal.y); j = int(np.argmin(dd))
            if dd[j] <= 45:
                i = novo_poste(q_cal.x, q_cal.y, "intermediario", -1)
                if i == len(XY): XY = np.vstack([XY, [postes[i]["x"], postes[i]["y"]]])
                vaos.append([j, i, "BT"]); a, b = nearest_points(Point(postes[i]["x"], postes[i]["y"]), g.exterior)
                melhor = (a.distance(b), i, (b.x, b.y)); intermediarios.append(i)
        if melhor is None:
            dd = np.hypot(XY[:, 0] - g.centroid.x, XY[:, 1] - g.centroid.y); j = int(np.argmin(dd))
            a, b = nearest_points(Point(XY[j]), g.exterior)
            subterraneos.append({"de": j, "ate": [round(b.x, 2), round(b.y, 2)], "m": round(a.distance(b), 1)})
            sem_rede.append(g.centroid); continue
    d, i, alvo = melhor
    postes[i]["carga"] += 1 if not grande else 0
    if grande: grandes.append({"poste": i, "xy": alvo, "area": round(g.area), "h": round(h, 1)}); postes[i]["trafo"] = True
    ramais.append({"de": i, "ate": [round(alvo[0], 2), round(alvo[1], 2)], "grande": grande})
print(len(ramais), "ramais;", len(sem_rede), "prédios sem poste a ≤30 m;", len(grandes), "grandes consumidores (trafo próprio)")

# ---------- rede contínua: liga ilhas de postes ao resto (vão mais curto que não passa por cima de prédio) ----------
def componentes():
    pai_ = list(range(len(postes)))
    def f(a):
        while pai_[a] != a: pai_[a] = pai_[pai_[a]]; a = pai_[a]
        return a
    for a, b, *_ in vaos: pai_[f(a)] = f(b)
    return [f(i) for i in range(len(postes))]
_ilhas_T12 = []
while True:
    comp = componentes(); grupos = defaultdict(list)
    for i, c in enumerate(comp): grupos[c].append(i)
    abertas = [g_ for g_ in grupos.values() if not any(set(g_) <= s for s in _ilhas_T12)]
    if len(abertas) <= 1: break
    menor = min(abertas, key=len); fora = np.array([i for i in range(len(postes)) if comp[i] != comp[menor[0]]])
    melhor = None
    for i in menor:
        d = np.hypot(XY[fora, 0] - XY[i, 0], XY[fora, 1] - XY[i, 1])
        for j in np.argsort(d)[:60]:
            seg = LineString([XY[i], XY[fora[j]]])
            if (seg.crosses(PRED) and d[j] > 3) or proibido(XY[i], XY[fora[j]]): continue
            if motivo_vao(B3(int(i)), B3(int(fora[j])), "ilha") is not None: continue        # T12: ilha só em travessia reta, mesmo nível
            if melhor is None or d[j] < melhor[0]: melhor = (float(d[j]), i, int(fora[j]))
            break
    if melhor is None:                                                   # T12: sem vão permitido a ilha fica sozinha (antes: ligava assim mesmo)
        print("ilha sem vão permitido (fica com trafo próprio):", menor[:3], XY[menor[0]])
        for i in menor: postes[i]["ilha_T12"] = True
        _ilhas_T12.append(set(menor)); continue
    a_, b_ = melhor[1], melhor[2]
    if melhor[0] > 40:                                   # vão longo: poste no meio, se o meio cai na calçada/terreno livre
        mx, my = (XY[a_] + XY[b_]) / 2
        if not ASF.contains(Point(mx, my)) and not _PRED8.contains(Point(mx, my)):
            m_ = novo_poste(mx, my, "intermediario", -1); XY = np.vstack([XY, [postes[m_]["x"], postes[m_]["y"]]]) if m_ == len(XY) else XY
            vaos.append([a_, m_, "BT"]); a_ = m_
        else: print("  vão longo fica (meio cai no asfalto/prédio):", XY[a_], XY[b_])
    vaos.append([a_, b_, "BT"]); print("ligada ilha de", len(menor), "postes com vão de", round(melhor[0], 1), "m")
# ---------- grafo, transformadores ----------
adj = defaultdict(list)
for a, b, _ in vaos:
    d = math.dist(XY[a], XY[b]); adj[a].append((b, d)); adj[b].append((a, d))
import heapq
def dijkstra(fontes, limite=1e9):
    dist = {s: 0.0 for s in fontes}; pai = {s: None for s in fontes}; h = [(0.0, s) for s in fontes]
    while h:
        d, u = heapq.heappop(h)
        if d > dist.get(u, 1e18) or d > limite: continue
        for v, w in adj[u]:
            nd = d + w
            if nd < dist.get(v, 1e18): dist[v] = nd; pai[v] = u; heapq.heappush(h, (nd, v))
    return dist, pai
carga = {i: p["carga"] for i, p in enumerate(postes) if p["carga"]}
trafos = [i for i, p in enumerate(postes) if p["trafo"]]
falta = dict(carga)
while falta:
    melhor = None
    for c in list(falta)[:: max(1, len(falta) // 300)] + list(falta):
        dist, _ = dijkstra([c], BT_RAIO)
        tot = sum(falta[k] for k in dist if k in falta)
        if melhor is None or tot > melhor[0]: melhor = (tot, c, dist)
    tot, c, dist = melhor
    # centro de carga do grupo -> poste que minimiza a soma das distâncias
    grupo = sorted([k for k in dist if k in falta], key=lambda k: dist[k])
    acum, sel = 0, []
    for k in grupo:
        if acum + falta[k] > CASAS_TRAFO and sel: break
        sel.append(k); acum += falta[k]
    melhor_t = min(sel, key=lambda k: sum(dijkstra([k], BT_RAIO * 2)[0].get(s, 1e6) * falta[s] for s in sel))
    trafos.append(melhor_t); postes[melhor_t]["trafo"] = True
    for k in sel: falta.pop(k, None)
print(len(trafos), "transformadores")

# ---------- primária 13,8 kV: árvore mínima de caminhos a partir da SE ----------
# ponto de entrada: poste mais próximo da SE; alimentadores = 4 primeiras ramificações por setor da cidade
ent = int(np.argmin(np.hypot(XY[:, 0] - SE[0], XY[:, 1] - SE[1])))
# canteiro (avenidas) mais barato -> a primária anda pelas avenidas, como numa cidade real
adj_mt = defaultdict(list)
for a, b, _ in vaos:
    d = math.dist(XY[a], XY[b]) * (0.55 if (postes[a]["canteiro"] and postes[b]["canteiro"]) else 1.0)
    adj_mt[a].append((b, d)); adj_mt[b].append((a, d))
def setor(x, y):
    if x < 180 and y < 188: return "AL-01 Vila/Arena oeste"
    if x < 560 and y >= 188: return "AL-02 Laje Nova/Centro"
    if x >= 560 and y >= 188: return "AL-03 Parque/Leste"
    return "AL-04 Praça/Arena"
SAIDAS = {"AL-01 Vila/Arena oeste": (770, 566), "AL-02 Laje Nova/Centro": (790, 566), "AL-03 Parque/Leste": (820, 566), "AL-04 Praça/Arena": (845, 566)}
def poste_perto(xy):
    return int(np.argmin(np.hypot(XY[:, 0] - xy[0], XY[:, 1] - xy[1])))
mt = {}; inalcancaveis = []; saidas = {}
for al, xy in SAIDAS.items():
    s0 = poste_perto(xy); saidas[al] = s0
    dist = {s0: 0.0}; pai = {s0: None}; h = [(0.0, s0)]
    while h:
        d, u = heapq.heappop(h)
        if d > dist[u]: continue
        for v, w in adj_mt[u]:
            if (min(u, v), max(u, v)) in mt: w *= 4.0          # cada alimentador por um caminho próprio (circuito duplo só se não houver outro)
            if d + w < dist.get(v, 1e18): dist[v] = d + w; pai[v] = u; heapq.heappush(h, (d + w, v))
    for t in trafos:
        if setor(*XY[t]) != al: continue
        if t not in dist: inalcancaveis.append(t); continue
        u = t
        while pai.get(u) is not None:
            mt.setdefault((min(u, pai[u]), max(u, pai[u])), al); u = pai[u]
for v in vaos:
    k = (min(v[0], v[1]), max(v[0], v[1]))
    v.append(mt.get(k, ""))
    if k in mt: v[2] = "MT"
# ligação das redes existentes (Vila e Laje Nova) ao poste novo mais próximo, com trafo de interligação
lig = []
for nome, filtro in (("Vila", lambda p: "Vila" in p["caminho"]), ("Laje Nova", lambda p: "LajeNova" in p["caminho"])):
    ex = [p for p in existentes if p["tipo"] == "energia" and p["ativo"] and filtro(p)]
    melhor = None
    for p in ex:
        d = np.hypot(XY[:, 0] - p["x"], XY[:, 1] - p["z"]); j = int(np.argmin(d))
        if melhor is None or d[j] < melhor[0]: melhor = (float(d[j]), j, p)
    if melhor: lig.append({"rede": nome, "de": melhor[1], "ate": [melhor[2]["x"], melhor[2]["z"]], "dist": round(melhor[0], 1)})
saida = {"SE": SE, "LT": LT_ENTRADA, "entrada": ent, "postes": postes, "vaos": vaos, "ramais": ramais, "trafos": trafos,
         "grandes": grandes, "sem_rede": [[round(p.x, 1), round(p.y, 1)] for p in sem_rede], "ligacoes_existentes": lig,
         "setores": {str(t): setor(XY[t][0], XY[t][1]) for t in trafos}, "inalcancaveis": inalcancaveis, "saidas": saidas, "subterraneos": subterraneos, "intermediarios": intermediarios,
         "existentes": [{"x": p["x"], "y": p["z"], "tipo": p["tipo"], "ativo": p["ativo"], "nome": p["nome"], "caminho": p["caminho"]} for p in existentes],
         "predios": [[list(map(lambda c: [round(c[0], 2), round(c[1], 2)], g.exterior.coords))] for g in predios]}
json.dump(saida, open(os.path.join(SAIDA_T12, "rede_nova_T12.json"), "w", encoding="utf-8"), ensure_ascii=False, default=lambda o: o.item() if hasattr(o, "item") else str(o))
print("MT", sum(v[2] == "MT" for v in vaos), "vãos; BT", sum(v[2] == "BT" for v in vaos), "; trafos sem caminho da SE:", len(inalcancaveis), "; ligações:", lig)
