# Rede de trânsito por FAIXAS (07/10/2026, Eduardo: "carro andando em cima da calçada, sem rota, desaparecendo"). A partir do
# traçado aprovado (unity/trafego_rede.json, de cidade_viaria.py):
#  • cada via é cortada nos nós (cruzamentos e rotatórias); cada trecho ganha as faixas da mão direita (Brasil): avenida 2 por
#    sentido (a 1,75 e 5,25 m do canteiro), coletora/local 1 por sentido (1,75 m do eixo), mão única 1 faixa no eixo (sentido
#    do desenho). A faixa termina na borda do cruzamento (linha de retenção) / da rotatória.
#  • conexões em cada cruzamento: de cada faixa que chega para as que saem (sem retorno); quem cruza o canteiro da avenida só
#    onde ele é aberto; conversão à direita pela faixa da direita, à esquerda pela da esquerda. Curva Bézier dentro do cruzamento.
#  • rotatória: anel no sentido anti-horário, entrada e saída em cada perna.
#  • conferência: todo ponto de faixa e de conversão dentro do asfalto (com folga de meia largura de carro).
# Saída: Assets/PipaVerse/Resources/Trafego/rede_trafego.json
import json, math, os, numpy as np
from shapely.geometry import LineString, Point, Polygon
from shapely.ops import substring, unary_union
PASTA = os.path.dirname(os.path.abspath(__file__))
R = json.load(open(os.path.join(PASTA, "unity", "trafego_rede.json")))
M = json.load(open(os.path.join(PASTA, "malha.json")))
OUT = os.path.join(PASTA, "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Resources", "Trafego", "rede_trafego.json")
FAIXA = 3.5
vias = R["vias"]; J = R["juncoes"]
for v in vias: v["ln"] = LineString(v["pts"])
# ---- asfalto (para a conferência)
def topo(nome):
    m = M.get(nome)
    if not m or not m["t"]: return []
    V = np.array(m["v"]); T = np.array(m["t"]); P = V[T]
    n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); ok = np.abs(n[:, 2]) > 0.5 * (np.linalg.norm(n, axis=1) + 1e-12)
    return [Polygon(t[:, :2]) for t in P[ok]]
asf = unary_union([p.buffer(0.02) for n in M if n.startswith("Asfalto") for p in topo(n) if p.area > 1e-6])
# ---- nós em cada via (posição ao longo da via)
nos = []                                       # {p, raio, rot, semaforo, cruzar, pernas}
for k, j in enumerate(J): j["id"] = k; nos.append(j)
cortes = {i: [] for i in range(len(vias))}     # via -> [(t, nó)]
for j in J:
    for pe in j["pernas"]:
        v = vias[pe["via"]]
        ref = Point(pe["borda"]) if j["rot"] else Point(j["p"])
        t = v["ln"].project(ref)
        if not any(abs(t - t2) < 1.0 and j2 is j for t2, j2 in cortes[pe["via"]]): cortes[pe["via"]].append((t, j))
# ---- trechos e faixas
faixas = []                                     # {id, pts, via, sentido, lado (0 = direita/externa), no_ini, no_fim, classe}
def offset(ln, d):
    g = ln.offset_curve(d, quad_segs=4, join_style="round")
    if g.geom_type != "LineString" or g.is_empty: return None
    return g
def recorta(ln, a, b):
    if b - a < 0.5: return None
    return substring(ln, a, b)
for vi, v in enumerate(vias):
    ln = v["ln"]; L = ln.length
    cs = sorted(set((round(t, 2), id(j)) for t, j in cortes[vi]))
    pos = sorted([(t, j) for t, j in cortes[vi]], key=lambda x: x[0])
    marcas = [(0.0, None)] + [(t, j) for t, j in pos if 0.5 < t < L - 0.5] + [(L, None)]
    # nós nas pontas (perto do começo/fim)
    for t, j in pos:
        if t <= 0.5: marcas[0] = (0.0, j)
        if t >= L - 0.5: marcas[-1] = (L, j)
    if v["fechada"]:
        continue                                                     # anéis de bairro: tratados como via normal abaixo
    for (ta, ja), (tb, jb) in zip(marcas[:-1], marcas[1:]):
        if ja is not None and ja is jb: continue                     # trecho por dentro da rotatória (atravessa a ilha)
        meio_ = ln.interpolate((ta + tb) / 2)
        if any(math.dist((meio_.x, meio_.y), jr["p"]) < jr["rot"] + 2.0 for jr in J if jr["rot"]): continue   # pedaço dentro do disco da rotatória
        def recuo(j, t, lado):
            if j is None: return 0.0
            if j["rot"]: return 1.5
            return j["raio"] + 1.0
        a = ta + recuo(ja, ta, 0); b = tb - recuo(jb, tb, 1)
        seg = recorta(ln, a, b)
        if seg is None: continue
        sentidos = [1] if v["mao_unica"] else [1, -1]
        for s in sentidos:
            base = seg if s == 1 else LineString(list(seg.coords)[::-1])
            n_f = v["faixas"]
            for k in range(n_f):
                d = (v["canteiro"] / 2 + FAIXA / 2 + k * FAIXA) if v["canteiro"] > 0 else (0.0 if v["mao_unica"] else FAIXA / 2 + k * FAIXA)
                lo = offset(base, -d) if d > 0 else base          # shapely: negativo = à direita do sentido
                if lo is None or lo.length < 1.0: continue
                faixas.append({"id": len(faixas), "pts": [list(map(lambda c: round(c, 2), q)) for q in lo.coords], "via": vi, "classe": v["classe"],
                               "lado": n_f - 1 - k, "no_ini": (ja if s == 1 else jb)["id"] if (ja if s == 1 else jb) else None,
                               "no_fim": (jb if s == 1 else ja)["id"] if (jb if s == 1 else ja) else None, "sentido": s, "k": k, "nf": n_f})
# anéis fechados (Arena, Praça, Parque): cortados nos nós do mesmo jeito, dando a volta
for vi, v in enumerate(vias):
    if not v["fechada"]: continue
    ln = v["ln"]; L = ln.length
    pos = sorted([(t, j) for t, j in cortes[vi]], key=lambda x: x[0])
    if not pos: pos = [(0.0, None)]
    for i in range(len(pos)):
        ta, ja = pos[i]; tb, jb = pos[(i + 1) % len(pos)]
        if tb <= ta: tb += L
        a = ta + (ja["raio"] + 1.0 if ja else 0); b = tb - (jb["raio"] + 1.0 if jb else 0)
        if b - a < 1: continue
        pts = [ln.interpolate(t % L) for t in np.arange(a, b, 2.0)] + [ln.interpolate(b % L)]
        seg = LineString([(p.x, p.y) for p in pts])
        for s in (1, -1):
            base = seg if s == 1 else LineString(list(seg.coords)[::-1])
            lo = offset(base, -FAIXA / 2)
            if lo is None: continue
            faixas.append({"id": len(faixas), "pts": [list(map(lambda c: round(c, 2), q)) for q in lo.coords], "via": vi, "classe": v["classe"], "lado": 0,
                           "no_ini": (ja if s == 1 else jb)["id"] if (ja if s == 1 else jb) else None, "no_fim": (jb if s == 1 else ja)["id"] if (jb if s == 1 else ja) else None,
                           "sentido": s, "k": 0, "nf": 1})
# ---- nó de cada ponta de faixa pela geometria (a ponta fica na borda do cruzamento ou da rotatória)
def no_perto(q, dirv, largo=False):
    """nó à FRENTE da ponta (fim: no sentido da faixa; início: atrás dela) — trecho curto entre dois cruzamentos pegava o errado"""
    melhor = None
    for jj in J:
        lim = (jj["rot"] + (8.0 if largo else 6.0)) if jj["rot"] else (jj["raio"] + (9.0 if largo else 4.0))
        d = math.dist(q, jj["p"])
        if (jj["p"][0] - q[0]) * dirv[0] + (jj["p"][1] - q[1]) * dirv[1] < -1.5: continue
        if d < lim and (melhor is None or d < melhor[0]): melhor = (d, jj["id"])
    return melhor[1] if melhor else None
def _d(a, b): L = math.dist(a, b) or 1; return ((b[0] - a[0]) / L, (b[1] - a[1]) / L)
for f in faixas:
    a0, a1 = f["pts"][0], f["pts"][1]; b0, b1 = f["pts"][-2], f["pts"][-1]
    f["no_ini"] = no_perto(a0, _d(a1, a0)) or no_perto(a0, _d(a1, a0), True); f["no_fim"] = no_perto(b1, _d(b0, b1)) or no_perto(b1, _d(b0, b1), True)

# ---- conexões
def bezier(p0, d0, p3, d3, n=12, k=0.45):
    L = math.dist(p0, p3); h = L * k
    p1 = (p0[0] + d0[0] * h, p0[1] + d0[1] * h); p2 = (p3[0] - d3[0] * h, p3[1] - d3[1] * h)
    out = []
    for i in range(n + 1):
        t = i / n; a = (1 - t) ** 3; b = 3 * t * (1 - t) ** 2; c = 3 * t * t * (1 - t); d = t ** 3
        out.append([round(a * p0[0] + b * p1[0] + c * p2[0] + d * p3[0], 2), round(a * p0[1] + b * p1[1] + c * p2[1] + d * p3[1], 2)])
    return out
def dir_fim(f):
    a, b = f["pts"][-2], f["pts"][-1]; L = math.dist(a, b) or 1; return ((b[0] - a[0]) / L, (b[1] - a[1]) / L)
def dir_ini(f):
    a, b = f["pts"][0], f["pts"][1]; L = math.dist(a, b) or 1; return ((b[0] - a[0]) / L, (b[1] - a[1]) / L)
chegam = {}; saem = {}
for f in faixas:
    if f["no_fim"] is not None: chegam.setdefault(f["no_fim"], []).append(f)
    if f["no_ini"] is not None: saem.setdefault(f["no_ini"], []).append(f)
conexoes = []
def avenida(f): return vias[f["via"]]["classe"] == "avenida"
for j in J:
    ent = chegam.get(j["id"], []); sai = saem.get(j["id"], [])
    if j["rot"]:
        # rotatória: anel anti-horário no raio da pista central; entrada e saída em cada perna
        c = j["p"]; rr = j["rot"] - 3.5
        def ang(p): return math.atan2(p[1] - c[1], p[0] - c[0])
        def anel(a0, a1, n=None):
            da = (a1 - a0) % (2 * math.pi)
            if da < 0.15: da += 2 * math.pi
            n = max(4, int(da * rr / 2.0))
            return [[round(c[0] + rr * math.cos(a0 + da * i / n), 2), round(c[1] + rr * math.sin(a0 + da * i / n), 2)] for i in range(n + 1)]
        for fe in ent:
            pe = fe["pts"][-1]; ae = ang(pe) + 0.18                    # entra um pouco adiante (anti-horário)
            for fs in sai:
                if fs["via"] == fe["via"] and fs["sentido"] != fe["sentido"]: continue
                ps = fs["pts"][0]; as_ = ang(ps) - 0.18
                pa = [c[0] + rr * math.cos(ae), c[1] + rr * math.sin(ae)]; pb = [c[0] + rr * math.cos(as_), c[1] + rr * math.sin(as_)]
                ta = (-math.sin(ae), math.cos(ae)); tb = (-math.sin(as_), math.cos(as_))
                pts = bezier(pe, dir_fim(fe), pa, ta, 6)[:-1] + anel(ae, as_) + bezier(pb, tb, ps, dir_ini(fs), 6)[1:]
                conexoes.append({"de": fe["id"], "para": fs["id"], "pts": pts, "tipo": "rot", "no": j["id"]})
        continue
    for fe in ent:
        de = dir_fim(fe)
        for fs in sai:
            if fs["via"] == fe["via"] and fs["sentido"] != fe["sentido"]: continue       # sem retorno
            ds = dir_ini(fs)
            cruz = de[0] * ds[1] - de[1] * ds[0]; dot = de[0] * ds[0] + de[1] * ds[1]
            mov = "reto" if dot > 0.7 else ("esq" if cruz > 0 else "dir")
            if dot < -0.7: continue                                                    # meia-volta no cruzamento: nunca
            # canteiro fechado: na avenida só segue reto/direita; da via lateral só entra à direita
            if not j["cruzar"] and (mov == "esq" or (mov == "reto" and not (avenida(fe) and avenida(fs)))): continue
            # faixa certa: direita sai da externa (lado 0), esquerda da interna (maior lado), reto mesma posição
            if mov == "dir" and (fe["lado"] != 0 or fs["lado"] != 0): continue
            if mov == "esq" and (fe["lado"] != fe["nf"] - 1 or fs["lado"] != fs["nf"] - 1): continue
            if mov == "reto" and fe["nf"] == fs["nf"] and fe["lado"] != fs["lado"]: continue
            if mov == "reto" and fe["nf"] != fs["nf"] and fs["lado"] != 0 and fe["lado"] != 0: continue
            conexoes.append({"de": fe["id"], "para": fs["id"], "pts": bezier(fe["pts"][-1], de, fs["pts"][0], ds), "tipo": mov, "no": j["id"]})
def no_largo(q):
    m = None
    for jj in J:
        d = math.dist(q, jj["p"]); lim = (jj["rot"] + 8.0) if jj["rot"] else (jj["raio"] + 9.0)
        if d < lim and (m is None or d < m[0]): m = (d, jj["id"])
    return m[1] if m else None
for f in faixas:
    if any(c["de"] == f["id"] for c in conexoes): continue
    if f["no_fim"] is None: continue
    j = J[f["no_fim"]]
    if j["rot"]: continue
    de = dir_fim(f)
    for fs in saem.get(j["id"], []):
        if fs["via"] == f["via"] and fs["sentido"] != f["sentido"]: continue
        ds = dir_ini(fs); cruz = de[0] * ds[1] - de[1] * ds[0]; dot = de[0] * ds[0] + de[1] * ds[1]
        mov = "reto" if dot > 0.7 else ("esq" if cruz > 0 else "dir")
        if dot < -0.7: continue
        if not j["cruzar"] and mov == "esq": continue
        if math.dist(f["pts"][-1], fs["pts"][0]) > 45: continue
        conexoes.append({"de": f["id"], "para": fs["id"], "pts": bezier(f["pts"][-1], de, fs["pts"][0], ds), "tipo": mov, "no": j["id"]})
# ---- continuação: via que emenda na outra ponta a ponta (sem cruzamento): liga a faixa à do mesmo lado
for f in faixas:
    if any(c["de"] == f["id"] for c in conexoes): continue
    de = dir_fim(f); cand = []
    for g in faixas:
        if g["via"] == f["via"]: continue
        dg = dir_ini(g); dist = math.dist(f["pts"][-1], g["pts"][0])
        if dist < 8 and de[0] * dg[0] + de[1] * dg[1] > -0.3 and g["lado"] == min(f["lado"], g["nf"] - 1): cand.append((dist, g))   # emenda reta ou esquina em L
    if cand:
        g = min(cand, key=lambda x: x[0])[1]
        conexoes.append({"de": f["id"], "para": g["id"], "pts": bezier(f["pts"][-1], de, g["pts"][0], dir_ini(g), 4), "tipo": "reto", "no": None})
# ---- ponta sem saída: retorno para a faixa do outro sentido do mesmo trecho (carro faz a volta e sai)
def mesma_pista(a, b):
    return a["via"] == b["via"] and a["sentido"] != b["sentido"] and math.dist(a["pts"][-1], b["pts"][0]) < 16
for f in faixas:
    if any(c["de"] == f["id"] for c in conexoes): continue
    volta = [g for g in faixas if mesma_pista(f, g)]
    if volta:
        g = min(volta, key=lambda g: math.dist(f["pts"][-1], g["pts"][0]))
        conexoes.append({"de": f["id"], "para": g["id"], "pts": bezier(f["pts"][-1], dir_fim(f), g["pts"][0], dir_ini(g)), "tipo": "retorno", "no": f["no_fim"]})
# ---- conferência: tudo dentro do asfalto (a 0,8 m da borda)
asf_in = asf.buffer(-1.3)   # meia largura do carro (0,9–1,25 m) + folga
def fora(pts):
    ln = LineString(pts); n = max(2, int(ln.length / 1.0))
    return sum(0 if asf_in.contains(ln.interpolate(i * ln.length / (n - 1))) else 1 for i in range(n)), n
# ---- ajuste: trajeto que encosta no meio-fio é empurrado para dentro (ponto mais próximo da pista útil) e suavizado
from shapely.ops import nearest_points
asf_f = asf.buffer(0.1).buffer(-0.1)                      # fecha emendas finas entre peças do asfalto (não são buraco no jogo)
asf_real = asf_f.buffer(-0.95); asf_alvo = asf_f.buffer(-1.2)
asf_in2 = asf_f.buffer(-1.4)
def ajustar(pts):
    pts = [list(p) for p in pts]
    for _ in range(30):
        mexeu = False
        for i in range(1, len(pts) - 1):
            q = Point(pts[i])
            if not asf_real.contains(q):
                n = nearest_points(asf_in2, q)[0]; pts[i] = [n.x, n.y]; mexeu = True
        if not mexeu: break
        for i in range(1, len(pts) - 1):                                 # suaviza (Laplace leve) sem mexer nas pontas
            pts[i] = [0.5 * pts[i][0] + 0.25 * (pts[i - 1][0] + pts[i + 1][0]), 0.5 * pts[i][1] + 0.25 * (pts[i - 1][1] + pts[i + 1][1])]
    for i in range(1, len(pts) - 1):                                     # passada final sem suavizar: ninguém fica no meio-fio
        q = Point(pts[i])
        if not asf_real.contains(q): n = nearest_points(asf_alvo, q)[0]; pts[i] = [n.x, n.y]
    return [[round(p[0], 2), round(p[1], 2)] for p in pts]
def densa(pts, passo=1.5):
    ln = LineString(pts); n = max(2, int(math.ceil(ln.length / passo)) + 1)
    return [list(ln.interpolate(i * ln.length / (n - 1)).coords[0]) for i in range(n)]
def fora_r(pts):
    ln = LineString(pts); n = max(2, int(ln.length / 0.5))
    return sum(0 if asf_real.contains(ln.interpolate(i * ln.length / (n - 1))) else 1 for i in range(n))
def dvec(a, b): L = math.dist(a, b) or 1; return ((b[0] - a[0]) / L, (b[1] - a[1]) / L)
for c in conexoes:
    if not fora_r(c["pts"]) or c["tipo"] == "rot": continue
    p0, p3 = c["pts"][0], c["pts"][-1]; d0 = dvec(c["pts"][0], c["pts"][1]); d3 = dvec(c["pts"][-2], c["pts"][-1])
    fe = next(f for f in faixas if f["id"] == c["de"]); fs = next(f for f in faixas if f["id"] == c["para"]); d0 = dir_fim(fe); d3 = dir_ini(fs)
    melhor = min((fora_r(bezier(p0, d0, p3, d3, 16, k)), abs(k - 0.45), bezier(p0, d0, p3, d3, 16, k)) for k in (0.2, 0.3, 0.38, 0.45, 0.55, 0.65, 0.8, 1.0))
    c["pts"] = melhor[2]
for c in conexoes:
    if fora_r(c["pts"]): c["pts"] = ajustar(densa(c["pts"]))
for f in faixas:
    if fora_r(f["pts"]): f["pts"] = [f["pts"][0]] + ajustar(densa(f["pts"]))[1:-1] + [f["pts"][-1]]
# pontas de faixa coladas no meio-fio (esquina em L de mão única): move a ponta para dentro e leva junto as conexões nela
def mover_ponta(p):
    q = Point(p)
    if asf_real.contains(q): return p
    n = nearest_points(asf_alvo, q)[0]; return [round(n.x, 2), round(n.y, 2)]
mapa = {}
for f in faixas:
    for k in (0, -1):
        novo = mover_ponta(f["pts"][k])
        if novo != f["pts"][k]: mapa[tuple(f["pts"][k])] = novo; f["pts"][k] = novo
for c in conexoes:
    for k in (0, -1):
        t = tuple(c["pts"][k])
        if t in mapa: c["pts"][k] = mapa[t]
    if mapa: c["pts"] = ajustar(densa(c["pts"]))
print("pontas movidas para longe do meio-fio:", len(mapa))
tf = tn = 0; ruins = []
for f in faixas:
    a, b = fora(f["pts"]); tf += a; tn += b
    if a > 0: ruins.append(("faixa", f["id"], vias[f["via"]]["nome"], a, b, f["pts"][len(f["pts"]) // 2]))
cf = cn = 0
for c in conexoes:
    a, b = fora(c["pts"]); cf += a; cn += b
    if a > 0: ruins.append(("conexao", c["no"], c["tipo"], a, b, c["pts"][len(c["pts"]) // 2]))
# beco sem saída: faixa sem conexão no fim
sem_saida = [f for f in faixas if not any(c["de"] == f["id"] for c in conexoes)]
print(f"faixas {len(faixas)}, conexões {len(conexoes)}; pontos fora do asfalto: faixas {tf}/{tn}, conexões {cf}/{cn}; faixas sem saída {len(sem_saida)}")
for r in sorted(ruins, key=lambda r: -r[3])[:25]: print("  ", r)
# ---- regras no fim de cada faixa: velocidade, PARE (via secundária em cruzamento sem semáforo), grupo do semáforo
RANK = {"avenida": 4, "coletora2": 3, "coletora": 3, "local": 2, "mao_unica": 1}
VMAX = {"avenida": 16.7, "coletora2": 13.9, "coletora": 11.1, "local": 8.3, "mao_unica": 8.3}
for f in faixas:
    f["vmax"] = VMAX[f["classe"]]; f["pare"] = False; f["grupo"] = -1; f["preferencia"] = False
    if f["no_fim"] is None: continue
    j = J[f["no_fim"]]
    if j["rot"]: f["preferencia"] = True; continue                       # dê a preferência na entrada da rotatória
    vias_no = [vias[pe["via"]] for pe in j["pernas"]]
    if j["semaforo"]:
        de = dir_fim(f); ref = None
        ents = sorted(chegam.get(j["id"], []), key=lambda g: g["id"])
        ref = dir_fim(ents[0]) if ents else de
        f["grupo"] = 0 if abs(de[0] * ref[0] + de[1] * ref[1]) > 0.7 else 1
    else:
        rmax = max(RANK[v["classe"]] for v in vias_no)
        principal = [v for v in vias_no if RANK[v["classe"]] == rmax]
        mais_longa = max(principal, key=lambda v: LineString(v["pts"]).length)
        f["pare"] = vias[f["via"]] is not mais_longa and not (len(chegam.get(j["id"], [])) <= 2)
# ---- postes de semáforo (padrão brasileiro): por aproximação, grupo focal na esquina da DIREITA de quem chega, na calçada, na
#      altura da linha de retenção; avenida com canteiro: repetidor no nariz do canteiro (lado esquerdo). Postes a < 3 m viram um só.
postes = []
for j in J:
    if not j["semaforo"]: continue
    aprox = {}
    for f in chegam.get(j["id"], []):
        aprox.setdefault((f["via"], f.get("sentido", 1)), []).append(f)
    for (vi, sen), fs in aprox.items():
        v = vias[vi]; ext = min(fs, key=lambda f: f["lado"]); de = dir_fim(ext); dir_ = (de[1], -de[0])    # direita de quem chega
        fim = ext["pts"][-1]
        meia = v["larg"] / 2
        # distância da faixa externa até a guia: (meia largura) − |deslocamento da faixa externa até o eixo|
        eixo_pt = LineString(v["pts"]).interpolate(LineString(v["pts"]).project(Point(fim)))
        desl = math.dist(fim, (eixo_pt.x, eixo_pt.y))
        q = (fim[0] + dir_[0] * (meia - desl + 1.1) - de[0] * 1.0, fim[1] + dir_[1] * (meia - desl + 1.1) - de[1] * 1.0)
        postes.append({"p": [round(q[0], 2), round(q[1], 2)], "olha": [round(-de[0], 3), round(-de[1], 3)], "no": j["id"], "grupo": ext["grupo"], "tipo": "principal"})
        if v["canteiro"] > 0:
            esq = (-dir_[0], -dir_[1]); r = (fim[0] + esq[0] * (desl - 0.0 + 0.0), fim[1])   # placeholder
            q2 = (eixo_pt.x - de[0] * 1.0, eixo_pt.y - de[1] * 1.0)                     # nariz do canteiro, no eixo
            postes.append({"p": [round(q2[0], 2), round(q2[1], 2)], "olha": [round(-de[0], 3), round(-de[1], 3)], "no": j["id"], "grupo": ext["grupo"], "tipo": "canteiro"})
# assento real (07/10, Eduardo: "semáforos em posições erradas ... dois do mesmo lado"): poste principal SÓ na calçada, repetidor
# SÓ no canteiro (o nariz pode ter ficado na abertura do canteiro), a 0,5 m da guia por dentro e a > 2 m de qualquer trajeto de
# carro; senão vai para o ponto válido mais perto (até 4 m principal / 8 m repetidor) ou sai.
from shapely.strtree import STRtree
TC = [p for n in M if n.startswith("Calcada") for p in topo(n) if p.area > 1e-6]
TK = [p for p in topo("Canteiros_centrais") + topo("Ilhas_rotatorias") if p.area > 1e-6]
ARV_C, ARV_K = STRtree(TC), STRtree(TK)
SEGS = []
for f in faixas: SEGS += [LineString([a, b]) for a, b in zip(f["pts"][:-1], f["pts"][1:])]
for c in conexoes: SEGS += [LineString([a, b]) for a, b in zip(c["pts"][:-1], c["pts"][1:]) if a != b]
ARV_S = STRtree(SEGS)
def dentro(arv, tris, x, y, m):
    for dx, dy in ((0, 0), (m, 0), (-m, 0), (0, m), (0, -m)):
        q = Point(x + dx, y + dy)
        if not any(tris[k].covers(q) for k in arv.query(q)): return False
    return True
def valido(arv, tris, x, y, m):
    if not dentro(arv, tris, x, y, m): return False
    q = Point(x, y); return not any(SEGS[k].distance(q) < 2.0 for k in ARV_S.query(q.buffer(2.0)))
assentados = []; fora_ = 0; movidos = 0
for pz in postes:
    arv, tris, lim, m = (ARV_C, TC, 4.0, 0.5) if pz["tipo"] == "principal" else (ARV_K, TK, 8.0, 0.4)
    x0, y0 = pz["p"]
    if valido(arv, tris, x0, y0, m): assentados.append(pz); continue
    achou = None
    for r in np.arange(0.25, lim + 0.01, 0.25):
        for a in np.linspace(0, 2 * math.pi, max(8, int(2 * math.pi * r / 0.25)), endpoint=False):
            x, y = x0 + r * math.cos(a), y0 + r * math.sin(a)
            if valido(arv, tris, x, y, m): achou = (x, y); break
        if achou: break
    if achou: pz["p"] = [round(achou[0], 2), round(achou[1], 2)]; assentados.append(pz); movidos += 1
    else: fora_ += 1
uniq = []
for pz in sorted(assentados, key=lambda x: x["tipo"] != "principal"):
    if any(math.dist(pz["p"], u["p"]) < 3.0 for u in uniq): continue                  # dois postes juntos: fica um só
    uniq.append(pz)
print(f"postes: assentados {len(assentados)} (movidos {movidos}), sem lugar válido {fora_}, depois de juntar {len(uniq)}")
print("postes de semáforo:", len(uniq), "| faixas com PARE:", sum(f["pare"] for f in faixas), "| com semáforo:", sum(f["grupo"] >= 0 for f in faixas))
json.dump({"faixas": [{k: f[k] for k in ("id", "pts", "classe", "lado", "no_ini", "no_fim", "vmax", "pare", "grupo", "preferencia")} for f in faixas], "postes": uniq,
           "conexoes": conexoes, "nos": [{"id": j["id"], "p": j["p"], "raio": j["raio"], "rot": j["rot"], "semaforo": j["semaforo"]} for j in J]},
          open(OUT, "w"))
json.dump({"ruins": ruins, "sem_saida": [f["id"] for f in sem_saida]}, open(os.path.join(PASTA, "unity", "trafego_auditoria.json"), "w"))
# prova com a meia largura real do maior carro (Kia: 0,95 m)
def fora_real(pts):
    ln = LineString(pts); n = max(2, int(ln.length / 0.5)); r = []
    for i in range(n):
        q = ln.interpolate(i * ln.length / (n - 1))
        if not asf_real.contains(q): r.append((round(q.x, 1), round(q.y, 1)))
    return r
rf = [(f["id"], fora_real(f["pts"])[:2]) for f in faixas if fora_real(f["pts"])]; rc = [(c["no"], c["tipo"], fora_real(c["pts"])[:2]) for c in conexoes if fora_real(c["pts"])]
print("lateral do carro (0,95 m) fora do asfalto:", len(rf), "faixas,", len(rc), "conexões", rf[:8], rc[:8])
