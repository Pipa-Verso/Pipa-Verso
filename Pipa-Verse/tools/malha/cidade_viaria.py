# Rede viária ÚNICA de Reelo City no padrão brasileiro (07/10/2026, Eduardo: "organizar todas as ruas de todas as regiões,
# padronizadas com o padrão da avenida, não pode ter prédios em cima das ruas, a conexão das saídas deve ser perfeita, as
# texturas devem ser as mesmas, padronizar as sinalizações ... seguindo o padrão de trânsito nacional brasileiro").
# Substitui geometria.py (que fica como histórico). Medidas: padrao_viario.py (CONTRAN / MBST, CTB art. 61, NBR 9050).
#   1. EIXOS: avenidas da planta (rede.json) + ruas de dentro dos 6 bairros (ruas_bairros.json, dos geradores de cada bairro)
#      + ligações bairro→avenida + ruas locais das quadras novas. Cada eixo tem CLASSE (avenida, coletora, local, mão única).
#   2. GRAFO: ponta solta encosta/prolonga até o eixo vizinho (T perfeito), sobra além do último cruzamento sai, nós com
#      3+ pernas = cruzamento; rotatória = nó especial.
#   3. GEOMETRIA: asfalto = união das pistas (largura da classe) com guia R 6 m; canteiro só em avenida; calçada 5 m fora dos
#      bairros e 3 m dentro (encosta nos prédios, mínimo 1,2 m); asfalto velho que sobrar dentro do bairro vira calçada.
#   4. PRÉDIOS: nenhum sobre pista + 1,2 m de calçada; os que invadem saem (lista _predios_removidos).
#   5. SINALIZAÇÃO HORIZONTAL (MBST Vol. IV): LFO amarela (tracejada 2/4 m; contínua 15 m antes do cruzamento; dupla contínua
#      na coletora 2+2), LMS branca tracejada entre faixas do mesmo sentido, linha de bordo branca, faixa de pedestre zebrada
#      de 4 m em toda perna de cruzamento, linha de retenção 1,6 m antes dela, linha de "dê a preferência" na rotatória.
#   6. SINALIZAÇÃO VERTICAL (Vol. I): semáforo nos cruzamentos principais da avenida; R-1 na via secundária; R-2 na entrada de
#      rotatória; R-19 com a velocidade da classe depois de cada cruzamento.
# Saída: tools/malha/malha.json (mesmo formato do montar_malha.py) + _sinais + _predios_removidos + _relatorio.
import json, math, os, sys
import numpy as np
import mapbox_earcut as earcut
from shapely.geometry import LineString, Point, Polygon, MultiPolygon, box
from shapely.ops import unary_union, substring
from shapely.geometry.polygon import orient
from shapely import STRtree
import padrao_viario as PV
PASTA = os.path.dirname(os.path.abspath(__file__))
R = json.load(open(os.path.join(PASTA, "rede.json"), encoding="utf-8"))
RB = json.load(open(os.path.join(PASTA, "ruas_bairros.json"), encoding="utf-8"))
Z_ASF, Z_CALC, Z_MARCA = 0.02, 0.15, 0.026
L_CANT, GUIA = 4.0, PV.GUIA_RAIO
def larg_pista(cl):                         # largura total entre guias (avenida inclui o canteiro)
    c = PV.CLASSES[cl]; n = c["faixas"] * (2 if c["dupla"] else 1); return n * PV.FAIXA + c["canteiro"]
RANK = {"avenida": 4, "coletora2": 3, "coletora": 3, "local": 2, "mao_unica": 1}
BN = R["bairros_novos"]; BH = R["bairros_hoje"]
bairros = {n: box(b[0], b[2], b[1], b[3]) for n, b in BN.items()}
bairros_u = unary_union(list(bairros.values()))
def poligonos(g):
    if g is None or g.is_empty: return []
    return list(g.geoms) if hasattr(g, "geoms") else [g]
R["rotatorias"].append({"c": [180.0, -130.0], "r": 20})
rot = [(Point(r["c"]), r["r"]) for r in R["rotatorias"]]
discos = unary_union([c.buffer(r + 2.0) for c, r in rot])

# ===================================================================== 1. EIXOS
vias = []
def nova_via(nome, pts, classe, zs=None, origem="", fechada=False, **kw):
    ln = LineString(pts)
    if zs is None: zs = [Z_ASF] * len(pts)
    v = dict(nome=nome, ln=ln, classe=classe, zs=list(zs), z_pts=[tuple(p) for p in pts], origem=origem, fechada=fechada, **kw)
    vias.append(v); return v
for v in R["vias"]:
    if not v["dupla"]: continue
    # 07/10: a avenida que chega na Vila pelo oeste estava em y 70 e a avenida da Vila em y 65 (degrau de 5 m no asfalto):
    # desce o trecho (e a curva da perimetral até y 110, aos poucos) para y 65
    v["pts"] = [[x, y - 5.0 * min(1.0, max(0.0, (110.0 - y) / 40.0))] if (-210 < x <= -94 and 60 < y < 110) else [x, y] for x, y in v["pts"]]
    ln = LineString(v["pts"]).simplify(0.01)
    if ln.length > 1: nova_via(v["nome"], list(ln.coords), "avenida", origem="avenida")
_vila_anel = LineString([(-125.0, 65.0), (-125.0, -100.0), (-120.6, -114.6), (-110.0, -122.0), (-95.0, -124.0), (180.0, -124.0)])   # chega reta (a rotatória acolhe 6 m fora do centro)
nova_via("Av_Anel_Vila", list(_vila_anel.coords), "avenida", origem="avenida")
for r_ in RB["ruas"]:
    nova_via(r_["nome"], r_["pts"], r_["classe"], r_["z"], origem="bairro:" + r_["bairro"], fechada=r_["fechada"], bairro=r_["bairro"])
VB = [v for v in vias if v["origem"].startswith("bairro")]
TREE_B = STRtree([v["ln"] for v in VB])
def z_em(v, p):
    """cota do eixo v no ponto (projeção) — interpola as cotas dos vértices originais"""
    pts, zs = v["z_pts"], v["zs"]
    if len(set(round(z, 2) for z in zs)) == 1: return zs[0]
    ln0 = LineString(pts); d = ln0.project(Point(p)); acc = 0.0
    for i in range(len(pts) - 1):
        L = math.dist(pts[i], pts[i + 1])
        if acc + L >= d or i == len(pts) - 2:
            t = 0.0 if L < 1e-9 else min(1.0, max(0.0, (d - acc) / L)); return zs[i] + (zs[i + 1] - zs[i]) * t
        acc += L
    return zs[-1]

# ---- ligações bairro -> avenida. Saídas: pontas do asfalto (pontas.json) + saídas dos anéis (Parque, Arena, Centro).
# Cada saída começa no EIXO da rua do bairro atrás dela (inclui o toco antigo: nada de vão) e vai reta até o eixo da avenida.
PT = json.load(open(os.path.join(PASTA, "pontas.json"), encoding="utf-8"))
INT = json.load(open(os.path.join(PASTA, "internas.json"), encoding="utf-8"))
ini_int = [tuple(r_["pts"][0]) for r_ in INT["ruas"]] + [tuple(r_["pts"][-1]) for r_ in INT["ruas"]]
def centro_novo(n): b = BN[n]; return ((b[0] + b[1]) / 2, (b[2] + b[3]) / 2)
saidas = []                                          # (bairro, ponto, direção, classe, modo)
for n, lst in PT.items():
    for q in lst:
        if n in ("Laje Nova", "Centro") and min(math.dist(q["novo"], t) for t in ini_int) < 12.0: continue   # resolvidas por dentro
        if n == "Vila" and q["novo"][0] < -80: continue          # saída oeste da Vila: a avenida da Vila emenda direto na da cidade
        dx_, dy_ = q["dir"]
        if abs(dx_) > math.cos(math.radians(8)): dx_, dy_ = (1.0 if dx_ > 0 else -1.0), 0.0          # encaixa no eixo (ruído do raster)
        elif abs(dy_) > math.cos(math.radians(8)): dx_, dy_ = 0.0, (1.0 if dy_ > 0 else -1.0)
        saidas.append((n, tuple(q["novo"]), (dx_, dy_), "coletora2" if q["larg"] >= 13.5 else "coletora" if q["larg"] >= 12 else "local", ""))
cx, cz = centro_novo("Parque Solto")
for lado, pos in [("S", -90.0), ("S", 100.0), ("W", -10.0), ("W", 52.9), ("E", -40.0), ("E", 50.0), ("N", -110.0), ("N", 30.0), ("N", 100.0)]:
    d = {"N": (0, 1), "S": (0, -1), "E": (1, 0), "W": (-1, 0)}[lado]
    saidas.append(("Parque Solto", (cx + (pos if lado in "NS" else d[0] * 167.0), cz + (pos if lado in "EW" else d[1] * 117.0)), d, "local", ""))
ax0, ax1, az0, az1 = BN["Arena"]
_cxC = (BN["Centro"][0] + BN["Centro"][1]) / 2 - 1.82
for p, d, cl in [((ax0 + 4, (az0 + az1) / 2), (-1, 0), "local"), ((ax1 - 4, 51.7), (1, 0), "local"),
                 (((ax0 + ax1) / 2, az0 + 4), (0, -1), "local"), ((_cxC, 161.0), (0, 1), "coletora")]:
    saidas.append(("Arena", p, d, cl, ""))
cx, cz = 340.0 + (BN["Centro"][0] - BH["Centro"][0]), 343.5 + (BN["Centro"][2] - BH["Centro"][2])
yb = 35.36
for sx in (-1, 1): saidas.append(("Centro", (cx + sx * 162.5, cz + yb), (sx, 0), "avenida", ""))          # bulevar
saidas.append(("Centro", (cx - 1.82, cz + 156.5), (0, 1), "avenida", "")); saidas.append(("Centro", (cx - 1.82, cz - 158.3), (0, -1), "avenida", ""))
# acessos secundários NO EIXO das ruas internas que chegam ao anel (cruzamento em cruz): O/L em y 107,9 (NO/NE_h1a) e −101,4
# (SO/SE_h5); N/S em x −93,34 e 98,28 (NO/NE_v1 e SO/SE_v1 alinhadas)
for (lx, ly), d, modo in [((-162.5, 107.9), (-1, 0), ""), ((-162.5, -101.4), (-1, 0), ""), ((162.5, 107.9), (1, 0), ""), ((162.5, -101.4), (1, 0), ""),
                          *([((-106.34, 156.5), (0, 1), ""), ((102.7, 156.5), (0, 1), ""), ((-106.34, -158.3), (0, -1), ""), ((102.7, -158.3), (0, -1), "")] if True else
                            [((-93.34, 156.5), (0, 1), ""), ((98.28, 156.5), (0, 1), ""), ((-93.34, -158.3), (0, -1), ""), ((98.28, -158.3), (0, -1), "")])]:
    saidas.append(("Centro", (cx + lx, cz + ly), d, "local", modo))
AV = [v for v in vias if v["classe"] == "avenida" and v["origem"] == "avenida"]
AVS = unary_union([v["ln"].buffer(larg_pista("avenida") / 2, cap_style="flat") for v in AV] + [c.buffer(r + 2.0) for c, r in rot])
def recua_ao_eixo(n, p, d):
    """volta pela direção oposta até o eixo da rua do bairro (até 45 m) — a ligação nasce no eixo, não na borda do asfalto"""
    raio = LineString([p, (p[0] - d[0] * 45, p[1] - d[1] * 45)]); melhor = None
    for v in VB:
        if v.get("bairro") != n: continue
        h = raio.intersection(v["ln"])
        for g in poligonos(h) if h.geom_type.startswith("Multi") else [h]:
            if g.is_empty or g.geom_type != "Point": continue
            t = raio.project(g)
            if melhor is None or t < melhor[0]: melhor = (t, (g.x, g.y), v)
    return melhor
n_lig = 0; LIG = []; nao_ligadas = []
for n, p, d, cl, modo in saidas:
    rec = recua_ao_eixo(n, p, d)
    p0, z0 = (rec[1], z_em(rec[2], rec[1])) if rec else (p, Z_ASF)
    # rua do bairro que já segue na mesma direção (ex.: LN_Rua_Baixa): a ligação começa onde ela termina (não duplica a pista)
    for _ in range(400):
        q = Point(p0[0] + d[0] * 0.5, p0[1] + d[1] * 0.5)
        ao_lado = [v for v in VB if v.get("bairro") == n and v["ln"].distance(q) < 0.8]
        if not ao_lado: break
        p0 = (q.x, q.y); z0 = z_em(ao_lado[0], p0)
    raio = LineString([p0, (p0[0] + d[0] * 260, p0[1] + d[1] * 260)])
    hit = raio.intersection(AVS)
    if hit.is_empty: nao_ligadas.append((n, p, "não encontra avenida")); continue
    dist = min(raio.project(Point(g.coords[0])) for g in poligonos(hit) if not g.is_empty)
    outros = unary_union([b for nm, b in bairros.items() if nm != n])
    if LineString([p0, (p0[0] + d[0] * dist, p0[1] + d[1] * dist)]).intersection(outros).length > 0.5:
        nao_ligadas.append((n, p, "atravessa outro bairro")); continue
    fim = (p0[0] + d[0] * (dist + larg_pista("avenida") / 2), p0[1] + d[1] * (dist + larg_pista("avenida") / 2))   # até o EIXO da avenida
    v = nova_via(f"Ligacao_{n}_{n_lig}", [p0, fim], cl, [z0, Z_ASF], origem="ligacao", bairro=n, modo=modo, d=d, p_aval=p0)
    LIG.append(v); n_lig += 1
for a_i, A in enumerate(LIG):
    for B in LIG[a_i + 1:]:
        fa, fb = A["ln"].coords[-1], B["ln"].coords[-1]
        da, db = A["d"], B["d"]
        if da[0] * db[0] + da[1] * db[1] > -0.95 or math.dist(fa, fb) > 40: continue          # sentidos opostos, mesma avenida
        lado = (-da[1], da[0]); dv = (fb[0] - fa[0]) * lado[0] + (fb[1] - fa[1]) * lado[1]
        if not (0.5 < abs(dv) < PV.ALINHAR_CRUZAMENTO): continue
        M_, F_ = (A, B) if A["ln"].length >= B["ln"].length else (B, A)     # M_ (mais longa) se desvia até o eixo de F_
        sg = 1 if M_ is A else -1; p0, f0 = M_["ln"].coords[0], M_["ln"].coords[-1]; d0 = M_["d"]; lado0 = (-d0[1], d0[0])
        L0 = M_["ln"].length
        if L0 < 45: continue
        def pt(t, desl): return (p0[0] + d0[0] * t + lado0[0] * desl, p0[1] + d0[1] * t + lado0[1] * desl)
        dvm = sg * dv
        pts_ = [p0, pt(L0 - 40, 0)] + [pt(L0 - 40 + 25 * k / 6, dvm * (1 - math.cos(math.pi * k / 6)) / 2) for k in range(1, 7)] + [pt(L0, dvm)]
        M_["ln"] = LineString(pts_); M_["z_pts"] = pts_; M_["zs"] = [M_["zs"][0]] + [M_["zs"][-1]] * (len(pts_) - 1)
        print(f"ligação {M_['nome']} desvia {dvm:+.1f} m para cruzar alinhada com {F_['nome']}")
# cantos do anel do Centro -> rotatória da esquina (perna diagonal)
for lx, ly in [(-159.64, 153.66), (159.64, 153.66), (-159.64, -155.48), (159.64, -155.48)]:
    a_ = (cx + lx, cz + ly); c_, r_ = min(rot, key=lambda t: t[0].distance(Point(a_)))
    nova_via(f"Ligacao_Centro_canto_{len(vias)}", [a_, (c_.x, c_.y)], "local", origem="ligacao", bairro="Centro")

# ---- vazios -> quadras novas com ruas locais (como antes, agora com a largura padrão da rua local)
E = R["eixos"]; cidade = box(E["oeste"], E["sul"], E["leste"], E["norte"]).buffer(-45.0, join_style="mitre").buffer(45.0, join_style="round", quad_segs=12)   # 07/10: cantos arredondados (R 45 m)
MORRO = box(-260.0, -340.0, 180.0, -138.0)                      # lago (margem começa em z −137) — o resto em volta da Vila é plano
CALC_FORA = PV.CLASSES["avenida"]["calcada"]
def corredor(v, extra=0.0): return v["ln"].buffer(larg_pista(v["classe"]) / 2 + extra, cap_style="flat")
_vias_tmp = unary_union([corredor(v, CALC_FORA) for v in vias] + [c.buffer(r + 2.0 + CALC_FORA) for c, r in rot])
vazios_todos = [g for g in poligonos(cidade.difference(bairros_u.buffer(1.0)).difference(_vias_tmp).difference(MORRO)) if g.area > 60]
vazios = [g for g in vazios_todos if g.area > 1500]
L_LOC = larg_pista("local"); LOCAIS = []
for vz in vazios:
    cs = list(vz.minimum_rotated_rectangle.exterior.coords)[:4]
    l1, l2 = math.dist(cs[0], cs[1]), math.dist(cs[1], cs[2])
    (a, b, c_) = (cs[0], cs[1], cs[2]) if l1 >= l2 else (cs[1], cs[2], cs[3])
    comp, larg_ = max(l1, l2), min(l1, l2)
    ux, uy = (b[0] - a[0]) / comp, (b[1] - a[1]) / comp; nx, ny = (c_[0] - b[0]) / larg_, (c_[1] - b[1]) / larg_
    ang = math.degrees(math.atan2(uy, ux)) % 90.0
    if min(ang, 90.0 - ang) > 8.0 or larg_ < 60.0: continue
    linhas = []
    if larg_ > 70:
        k = int(larg_ // 75)
        for i in range(1, k + 1):
            t = larg_ * i / (k + 1); p0 = (a[0] + nx * t - ux * 20, a[1] + ny * t - uy * 20)
            linhas.append(LineString([p0, (p0[0] + ux * (comp + 40), p0[1] + uy * (comp + 40))]))
    if comp > 120:
        k = int(comp // 95)
        for i in range(1, k + 1):
            t = comp * i / (k + 1); p0 = (a[0] + ux * t - nx * 20, a[1] + uy * t - ny * 20)
            linhas.append(LineString([p0, (p0[0] + nx * (larg_ + 40), p0[1] + ny * (larg_ + 40))]))
    for ln_ in linhas:
        g_ = ln_.intersection(vz.buffer(CALC_FORA + 5.0)).difference(bairros_u.buffer(6.0))
        for seg in poligonos(g_) if g_.geom_type.startswith("Multi") else [g_]:
            if seg.geom_type == "LineString" and seg.length > 25: LOCAIS.append(seg)
_rede = unary_union([corredor(v, 0.5) for v in vias] + [c.buffer(r + 2.5) for c, r in rot])
for _ in range(3):
    novos = []
    for i, l_ in enumerate(LOCAIS):
        outros = unary_union([_rede] + [o.buffer(L_LOC / 2) for j, o in enumerate(LOCAIS) if j != i])
        g = l_.intersection(outros.boundary)
        cortes = sorted(l_.project(q) for q in ([g] if g.geom_type == "Point" else [q for q in getattr(g, "geoms", []) if q.geom_type == "Point"]))
        a0 = 0.0 if outros.distance(Point(l_.coords[0])) < 0.5 else (cortes[0] if cortes else None)
        a1 = l_.length if outros.distance(Point(l_.coords[-1])) < 0.5 else (cortes[-1] if cortes else None)
        if a0 is None or a1 is None or a1 - a0 < 25: continue
        novos.append(substring(l_, a0, a1))
    LOCAIS = novos
def alinha_local(l_):
    cs = list(l_.coords); melhor = None
    for k in (0, -1):
        p = cs[k]; q = cs[1] if k == 0 else cs[-2]; dx, dy = p[0] - q[0], p[1] - q[1]; L = math.hypot(dx, dy) or 1; dx, dy = dx / L, dy / L
        lado = (-dy, dx)
        alvos = [w for w in vias if w["origem"] in ("ligacao",)] + [LineString(o.coords) for o in LOCAIS if o is not l_]
        for w in alvos:
            ln = w["ln"] if isinstance(w, dict) else w
            for e in (ln.coords[0], ln.coords[-1]):
                vx, vz = e[0] - p[0], e[1] - p[1]; al = vx * dx + vz * dy; dv = vx * lado[0] + vz * lado[1]
                if 5 < al < larg_pista("avenida") + 30 and 0.3 < abs(dv) < PV.ALINHAR_CRUZAMENTO and (melhor is None or abs(dv) < abs(melhor[0])): melhor = (dv, lado)
    if melhor is None: return l_
    dv, lado = melhor
    print(f"rua local alinhada {dv:+.1f} m com a rua do outro lado da avenida")
    return LineString([(x + lado[0] * dv, y + lado[1] * dv) for x, y in cs])
LOCAIS = [alinha_local(l_) for l_ in LOCAIS]
for i, l_ in enumerate(LOCAIS): nova_via(f"Rua_local_{i}", list(l_.coords), "local", origem="local")
# acesso "livre" do Centro com rua local do outro lado (≤ 25 m de desencontro) -> alinha os eixos
for lig in [w for w in LIG if w.get("modo") == "livre"]:
    p0 = lig["p_aval"]; d = lig["d"]; lado = (-d[1], d[0]); melhor = None
    for l_ in LOCAIS:
        for e in (l_.coords[0], l_.coords[-1]):
            vx, vz = e[0] - p0[0], e[1] - p0[1]; al = vx * d[0] + vz * d[1]; dv = vx * lado[0] + vz * lado[1]
            if 0 < al < lig["ln"].length + 30 and abs(dv) < PV.ALINHAR_CRUZAMENTO and (melhor is None or abs(dv) < abs(melhor)): melhor = dv
    if melhor is None: continue
    (ax_, ay_), (bx_, by_) = lig["ln"].coords
    lig["ln"] = LineString([(ax_ + lado[0] * melhor, ay_ + lado[1] * melhor), (bx_ + lado[0] * melhor, by_ + lado[1] * melhor)]); lig["z_pts"] = list(lig["ln"].coords)
    print(f"acesso {lig['nome']} alinhado {melhor:+.1f} m com a rua da frente")

# ===================================================================== 2. GRAFO: encostar pontas, tirar sobras, achar nós
def em_rot(p): return any(c.distance(Point(p)) < r + 2.5 for c, r in rot)
PRED_U = unary_union([Polygon(p_["pol"]).buffer(-0.3) for p_ in RB["predios"] if Polygon(p_["pol"]).is_valid])
def ponta_livre(v, k):
    p = Point(v["ln"].coords[k]); return not any(w is not v and w["ln"].distance(p) < 0.3 for w in vias) and not em_rot(p.coords[0])
for _ in range(2):
    for v in vias:
        if v["fechada"]: continue
        cs = list(v["ln"].coords)
        for k in (0, -1):
            if not ponta_livre(v, k): continue
            p = cs[k]; q = cs[1] if k == 0 else cs[-2]; dx, dy = p[0] - q[0], p[1] - q[1]; L = math.hypot(dx, dy) or 1; dx, dy = dx / L, dy / L
            alvo = None
            for w in vias:                                  # encosta: eixo vizinho dentro da meia pista dele + 2 m
                if w is v: continue
                dd = w["ln"].distance(Point(p))
                if dd < larg_pista(w["classe"]) / 2 + 2.0 and (alvo is None or dd < alvo[0]):
                    pp = w["ln"].interpolate(w["ln"].project(Point(p))); alvo = (dd, (pp.x, pp.y))
            if alvo is None:                                # prolonga: até 45 m na mesma direção, para no primeiro eixo, sem atravessar prédio
                raio = LineString([p, (p[0] + dx * 45, p[1] + dy * 45)]); best = None
                for w in vias:
                    if w is v: continue
                    h = raio.intersection(w["ln"])
                    for g in ([h] if h.geom_type == "Point" else [g for g in getattr(h, "geoms", []) if g.geom_type == "Point"]):
                        t = raio.project(g)
                        if t > 0.05 and (best is None or t < best[0]): best = (t, (g.x, g.y))
                if best and not LineString([p, best[1]]).buffer(larg_pista(v["classe"]) / 2).intersects(PRED_U): alvo = best
            if alvo:
                cs[k] = alvo[1]; v["ln"] = LineString(cs)
# 08/10 (Eduardo #5): rua local que chega no paredão da Laje Nova sobe por rampa até a rua alta (nada de balão) — rampas_paredao.py
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "rampas_paredao.py"), encoding="utf-8").read())
_LNbox = box(BN["Laje Nova"][0], BN["Laje Nova"][2], BN["Laje Nova"][1], BN["Laje Nova"][3])
RAMPAS = perfil(vias, _LNbox, Z_ASF, z_em)
# pontos de cruzamento entre eixos (e entradas de rotatória)
def cota_eixo(v, q):
    """cota da via no ponto (ruas de bairro têm cota própria; as geradas ficam no asfalto padrão)"""
    return z_em(v, q) if v.get("zs") and v.get("z_pts") else Z_ASF
def mesma_cota(v, w, q, tol=1.0):
    """só é cruzamento se as duas vias estão na mesma altura ali (rua do chão sob a rua alta da Laje Nova não é cruzamento)"""
    return abs(cota_eixo(v, q) - cota_eixo(w, q)) < tol
cruz = []
for i, v in enumerate(vias):
    for w in vias[i + 1:]:
        h = v["ln"].intersection(w["ln"])
        for g in ([h] if h.geom_type == "Point" else [g for g in getattr(h, "geoms", []) if g.geom_type == "Point"]):
            if not em_rot((g.x, g.y)) and mesma_cota(v, w, (g.x, g.y)): cruz.append((g.x, g.y))
# ponta que encosta no eixo de outra rua (por milímetros a interseção numérica falha): também é cruzamento em T
for v in vias:
    if v["fechada"]: continue
    for q in (v["ln"].coords[0], v["ln"].coords[-1]):
        for w in vias:
            if w is v: continue
            if w["ln"].distance(Point(q)) < 1.0 and mesma_cota(v, w, q):
                pp = w["ln"].interpolate(w["ln"].project(Point(q)))
                if not em_rot((pp.x, pp.y)) and not any(math.dist((pp.x, pp.y), c) < 0.5 for c in cruz): cruz.append((pp.x, pp.y))
nos = []                                                       # agrupa a 3 m
for p in cruz:
    for n_ in nos:
        if math.dist(p, n_["p"]) < 8.0: n_["ps"].append(p); n_["p"] = tuple(np.mean(n_["ps"], axis=0)); break
    else: nos.append({"p": p, "ps": [p]})
# sobras: trecho além do último cruzamento com menos de 10 m e ponta livre -> sai (canto que passa do anel, toco)
for v in vias:
    if v["fechada"]: continue
    ln = v["ln"]; ts = sorted(ln.project(Point(n_["p"])) for n_ in nos if ln.distance(Point(n_["p"])) < 1.0)
    if not ts: continue
    a0, a1 = 0.0, ln.length
    if ts[0] > 0.5 and ts[0] < 10.0 and ponta_livre(v, 0): a0 = ts[0]
    if ln.length - ts[-1] > 0.5 and ln.length - ts[-1] < 10.0 and ponta_livre(v, -1): a1 = ts[-1]
    if (a0, a1) != (0.0, ln.length): v["ln"] = substring(ln, a0, a1)
# pontas que continuam soltas (07/10, Eduardo: "saídas indo para lugar nenhum"): rua gerada volta até o último cruzamento (ou sai);
# rua do bairro ganha balão de retorno (raio 8 m) para o carro fazer a volta dentro do asfalto
BALOES = []
# rua gerada que chega no paredão da Laje Nova (patamar alto, 12 m acima): para 10 m antes do bairro e ganha balão de retorno
_LN = BN["Laje Nova"]; LN_PAREDE = box(_LN[0], _LN[2], _LN[1], _LN[3]).buffer(10.0, join_style="mitre")
for v in vias:
    if v["origem"] != "local" or v["fechada"] or v.get("rampa"): continue
    ln = v["ln"]
    for k in (0, -1):
        q = Point(ln.coords[k])
        if not LN_PAREDE.contains(q): continue
        fora = ln.difference(LN_PAREDE)
        partes = [g for g in ([fora] if fora.geom_type == "LineString" else list(getattr(fora, "geoms", []))) if g.length > 1]
        if not partes: continue
        parte = max(partes, key=lambda g: g.length); ln = parte; v["ln"] = ln
        fim = ln.coords[0] if Point(ln.coords[0]).distance(q) < Point(ln.coords[-1]).distance(q) else ln.coords[-1]
        BALOES.append((tuple(fim), 8.0)); print("rua local parada antes do paredão da Laje Nova:", v["nome"], tuple(round(c, 1) for c in fim))
def solta(q):
    P_ = Point(q)
    if em_rot(q): return False
    if any(math.dist(q, n_["p"]) < 3.5 for n_ in nos): return False
    return not any(w["ln"].distance(P_) < 0.5 for w in vias if w["ln"].distance(P_) < 0.5 and not (list(w["ln"].coords)[0] == q or list(w["ln"].coords)[-1] == q)) and         sum(1 for w in vias if min(math.dist(q, list(w["ln"].coords)[0]), math.dist(q, list(w["ln"].coords)[-1])) < 0.5) <= 1
tirar_v = []
for v in vias:
    if v["fechada"]: continue
    cs = list(v["ln"].coords)
    for k in (0, -1):
        q = cs[k]
        if any(math.dist(q, b_[0]) < 0.5 for b_ in BALOES): continue
        if not solta(q): continue
        if v["origem"] in ("local", "ligacao"):
            ts = sorted(v["ln"].project(Point(n_["p"])) for n_ in nos if v["ln"].distance(Point(n_["p"])) < 3.0)
            if not ts: tirar_v.append(v); break
            v["ln"] = substring(v["ln"], ts[0], v["ln"].length) if k == 0 else substring(v["ln"], 0, ts[-1]); cs = list(v["ln"].coords)
            if v["ln"].length < 5: tirar_v.append(v); break
        else:
            BALOES.append((q, 8.0))
for v in tirar_v:
    if v in vias: vias.remove(v)
print("pontas soltas: vias tiradas", [v["nome"] for v in tirar_v], "| balões de retorno", [(round(q[0]), round(q[1])) for q, r in BALOES])
# pernas de cada nó
def pernas_no(p, tol=3.0):
    out = []
    for v in vias:
        ln = v["ln"]
        if ln.distance(Point(p)) > tol: continue
        t = ln.project(Point(p))
        for sgn in (1, -1):
            t2 = t + sgn * 8.0
            if (not v["fechada"]) and (t2 < 0 or t2 > ln.length):
                if (sgn == 1 and ln.length - t < 2.0) or (sgn == -1 and t < 2.0): continue
            q = ln.interpolate(t2 % ln.length if v["fechada"] else min(max(t2, 0), ln.length))
            dx, dy = q.x - p[0], q.y - p[1]; L = math.hypot(dx, dy)
            if L > 1.0: out.append({"via": v, "u": (dx / L, dy / L), "t": t, "sgn": sgn})
    # pernas de uma via em outra cota (rua alta da Laje Nova por cima) não fazem parte deste cruzamento
    if len(out) > 1:
        cotas = [cota_eixo(o["via"], p) for o in out]
        ref = max(set(round(c, 0) for c in cotas), key=lambda c: (sum(abs(x - c) < 1.0 for x in cotas), -c))
        out = [o for o, c in zip(out, cotas) if abs(c - ref) < 1.0]
    return out
JUNC = []
for n_ in nos:
    ps = pernas_no(n_["p"], 3.0 + max(math.dist(n_["p"], q) for q in n_["ps"]))   # nós agrupados: tolerância cobre todos os pontos
    if len(ps) >= 3: JUNC.append({"p": n_["p"], "pernas": ps})
for c, r in rot:                                               # rotatória: cada eixo que chega ao círculo é uma perna
    ps = []
    for v in vias:
        h = v["ln"].intersection(c.buffer(r + 2.0).exterior)
        for g in ([h] if h.geom_type == "Point" else [g for g in getattr(h, "geoms", []) if g.geom_type == "Point"]):
            t_ = v["ln"].project(g); qa_, qb_ = v["ln"].interpolate(max(0, t_ - 3)), v["ln"].interpolate(min(v["ln"].length, t_ + 3))
            dx, dy = qb_.x - qa_.x, qb_.y - qa_.y; L = math.hypot(dx, dy) or 1; dx, dy = dx / L, dy / L    # direção DA RUA, não radial
            if dx * (g.x - c.x) + dy * (g.y - c.y) < 0: dx, dy = -dx, -dy                                   # apontando para fora
            ps.append({"via": v, "u": (dx, dy), "borda": (g.x, g.y)})
    JUNC.append({"p": (c.x, c.y), "pernas": ps, "rot": r})
for j in JUNC:                                                 # raio da área do cruzamento: maior meia-largura das outras pernas + guia
    if "rot" in j: j["raio"] = j["rot"] + 2.0; continue
    j["raio"] = max(larg_pista(pe["via"]["classe"]) / 2 for pe in j["pernas"]) + 2.0
print("eixos:", len(vias), "| ligações:", n_lig, "| cruzamentos:", sum(1 for j in JUNC if "rot" not in j), "| rotatórias:", len(rot),
      "| sem ligação:", nao_ligadas)

# ===================================================================== 3. GEOMETRIA
def eh_elevada(v): return max(v["zs"]) > 1.0
pecas = {id(v): v["ln"].buffer(larg_pista(v["classe"]) / 2, cap_style="flat", join_style="round") for v in vias}
chao = [v for v in vias if not eh_elevada(v)]; altas = [v for v in vias if eh_elevada(v)]
asf_chao = unary_union([pecas[id(v)] for v in chao] + [c.buffer(r + 2.0) for c, r in rot] + [Point(q).buffer(r) for q, r in BALOES])
asf_chao = asf_chao.buffer(GUIA, join_style="round").buffer(-GUIA, join_style="round")
ilhas = unary_union([c.buffer(r - 9.0) for c, r in rot])
asf_chao = asf_chao.difference(ilhas)
def arredonda_convexos(g, R_, giro_min=30.0):
    """corta cada quina convexa (giro > giro_min) com um arco de raio até R_ (limitado por 45 % das arestas vizinhas)"""
    cortes_ = []
    for pol in poligonos(g):
        for anel in [pol.exterior] + list(pol.interiors):
            cs = list(anel.coords)[:-1]; n_ = len(cs)
            if n_ < 3: continue
            area2 = sum(cs[i][0] * cs[(i + 1) % n_][1] - cs[(i + 1) % n_][0] * cs[i][1] for i in range(n_))
            for i in range(n_):
                a, b, c = cs[i - 1], cs[i], cs[(i + 1) % n_]
                e1 = (a[0] - b[0], a[1] - b[1]); e2 = (c[0] - b[0], c[1] - b[1]); l1, l2 = math.hypot(*e1), math.hypot(*e2)
                if l1 < 1e-6 or l2 < 1e-6: continue
                cr = (b[0] - a[0]) * (c[1] - b[1]) - (b[1] - a[1]) * (c[0] - b[0])
                if cr * area2 <= 0: continue                     # côncava (já arredondada pelo fechamento)
                ang = math.acos(max(-1, min(1, (e1[0] * e2[0] + e1[1] * e2[1]) / (l1 * l2))))   # ângulo interno
                if math.degrees(math.pi - ang) < giro_min: continue
                t = min(R_ / math.tan(ang / 2), 0.45 * l1, 0.45 * l2); r_ = t * math.tan(ang / 2)
                u1 = (e1[0] / l1, e1[1] / l1); u2 = (e2[0] / l2, e2[1] / l2)
                p1 = (b[0] + u1[0] * t, b[1] + u1[1] * t); p2 = (b[0] + u2[0] * t, b[1] + u2[1] * t)
                bis = (u1[0] + u2[0], u1[1] + u2[1]); lb = math.hypot(*bis) or 1; dc = r_ / math.sin(ang / 2)
                cc = (b[0] + bis[0] / lb * dc, b[1] + bis[1] / lb * dc)
                a1, a2 = math.atan2(p1[1] - cc[1], p1[0] - cc[0]), math.atan2(p2[1] - cc[1], p2[0] - cc[0])
                da = (a2 - a1 + math.pi) % (2 * math.pi) - math.pi
                arco = [(cc[0] + r_ * math.cos(a1 + da * k / 8), cc[1] + r_ * math.sin(a1 + da * k / 8)) for k in range(9)]
                pc = Polygon([b] + arco)
                if pc.is_valid and pc.area > 0.01: cortes_.append(pc)
    return g.difference(unary_union(cortes_)) if cortes_ else g
asf_chao = arredonda_convexos(asf_chao, GUIA)
# pé das rampas: a peça elevada não pode ficar por cima do asfalto da rua onde chega (degrau) — recorta ali (só nas pontas que
# chegam no nível da rua; viaduto que passa por cima de outra rua continua inteiro)
PE_RAMPA = {}
for v in altas:
    cortes = []
    for k in (0, -1):
        q = v["ln"].coords[k]
        if abs(z_em(v, q) - Z_ASF) < 0.6: cortes.append(asf_chao.intersection(Point(q).buffer(14.0)))
    PE_RAMPA[id(v)] = unary_union(cortes) if cortes else None
asf_altas = {id(v): (pecas[id(v)].difference(PE_RAMPA[id(v)]) if PE_RAMPA[id(v)] is not None else pecas[id(v)]) for v in altas}
# ruas altas que se juntam (rampa entrando na rua): a área comum fica só na rua, a rampa começa onde ela acaba (antes as duas
# malhas ficavam uma em cima da outra na mesma cota = z-fighting)
_tomado = None
for v in sorted(altas, key=lambda v: "Rampa" in v["nome"]):
    g = asf_altas[id(v)]
    if _tomado is not None: g = g.difference(_tomado)
    asf_altas[id(v)] = g; _tomado = g if _tomado is None else _tomado.union(g)
asf_todo = unary_union([asf_chao] + list(asf_altas.values()))
# prédios: nenhum sobre a pista + 1,2 m (faixa livre NBR 9050) na mesma cota
pred = [(p, Polygon(p["pol"])) for p in RB["predios"]]
TREE_V = STRtree([pecas[id(v)].buffer(PV.FAIXA_LIVRE_CALCADA) for v in vias])
removidos = []
for p, pol in pred:
    for k in TREE_V.query(pol):
        v = vias[k]
        if pecas[id(v)].buffer(PV.FAIXA_LIVRE_CALCADA).intersection(pol).area < 0.5: continue
        zr = z_em(v, pol.centroid.coords[0]) if v["origem"].startswith("bairro") or v["origem"] == "ligacao" else Z_ASF
        if p["base"] <= zr + 3.0: removidos.append((p, v["nome"])); break
# antes de tirar, RECUA: desloca o prédio para dentro da quadra (perpendicular à rua que ele invade) só o necessário,
# se no lugar novo ele não invadir outra rua nem encostar em outro prédio. Só sai o que não couber.
livre_v = unary_union([pecas[id(v)].buffer(PV.FAIXA_LIVRE_CALCADA) for v in vias] + [discos])
pols = {p["nome"]: pol for p, pol in pred}
movidos, ficam_rem = [], []
for p, nm in removidos:
    pol = pols[p["nome"]]; v = next(w for w in vias if w["nome"] == nm)
    q = v["ln"].interpolate(v["ln"].project(pol.centroid)); ux, uy = pol.centroid.x - q.x, pol.centroid.y - q.y; L = math.hypot(ux, uy) or 1; ux, uy = ux / L, uy / L
    outros = unary_union([pp for n2, pp in pols.items() if n2 != p["nome"]])
    feito = None
    for k in range(1, 41):
        d = 0.25 * k; cand = Polygon([(x + ux * d, y + uy * d) for x, y in pol.exterior.coords])
        if cand.intersection(livre_v).area < 0.05 and not cand.buffer(-0.1).intersects(outros): feito = (d, cand); break
    if feito: movidos.append((p, nm, round(ux * feito[0], 2), round(uy * feito[0], 2))); pols[p["nome"]] = feito[1]
    else: ficam_rem.append((p, nm))
removidos = ficam_rem
nomes_rem = {p["nome"] for p, _ in removidos}
predios_ficam = unary_union([pol for n2, pol in pols.items() if n2 not in nomes_rem])
# canteiros: só avenida, abertos nos cruzamentos principais e nas rotatórias
cortes = unary_union([Point(j["p"]).buffer(j["raio"] + 1.0) for j in JUNC if "rot" not in j
                      and any((pe["via"]["classe"] != "avenida" or pe["via"]["origem"] == "ligacao") and not pe["via"].get("riro") for pe in j["pernas"])] +
                     [Point(j["p"]).buffer(j["raio"] + 1.0) for j in JUNC if "rot" not in j and sum(pe["via"]["classe"] == "avenida" for pe in j["pernas"]) >= 3])   # avenida com avenida (T ou cruz): abre
cant = unary_union([v["ln"].buffer(L_CANT / 2, cap_style="flat") for v in vias if v["classe"] == "avenida"])
cant = cant.difference(cortes).difference(discos.buffer(5.0)).intersection(asf_chao.buffer(-0.5))
cant = unary_union([g for g in poligonos(cant) if g.area > 40])        # sem toco de canteiro solto no cruzamento
cant = arredonda_convexos(cant, L_CANT / 2 - 0.05, giro_min=20.0)            # nariz do canteiro arredondado
asf_pista = asf_chao.difference(cant)
# calçadas: fora dos bairros 5 m (fecha vãos de até 16 m até o bairro); dentro 3 m, encostando nos prédios
faixa = asf_chao.union(ilhas).buffer(CALC_FORA, join_style="round")
faixa = faixa.union(faixa.union(bairros_u).buffer(8.0, join_style="mitre").buffer(-8.0, join_style="mitre").difference(bairros_u).intersection(faixa.buffer(16.0)))
calc_fora = faixa.difference(asf_todo).difference(ilhas).difference(bairros_u)
dentro = unary_union([pecas[id(v)].buffer(PV.CLASSES[v["classe"]]["calcada"], join_style="round") for v in vias]).intersection(bairros_u)
# asfalto VELHO de dentro dos bairros que não é mais pista (bulevar de 3 pistas, rua de 9 m que virou 7 m...) vira calçada
T_ = os.path.join(PASTA, "..", "trafego"); G_ = json.load(open(os.path.join(PASTA, "hoje_asfalto.json"))); NX_, NZ_, X0_, Z0_ = G_["nx"], G_["nz"], G_["x0"], G_["z0"]
RAW_ = np.fromfile(os.path.join(PASTA, "hoje_asfalto.bin"), dtype=np.uint8, count=NX_ * NZ_).reshape(NZ_, NX_).astype(bool)
velho = []
for n_, h_ in BH.items():
    v_ = BN[n_]; dx_, dz_ = v_[0] - h_[0], v_[2] - h_[2]
    i0_, i1_, j0_, j1_ = int(h_[0] - X0_), int(h_[1] - X0_), int(h_[2] - Z0_), int(h_[3] - Z0_)
    for j in range(j0_, j1_):
        row = RAW_[j, i0_:i1_]; i = 0
        while i < len(row):
            if not row[i]: i += 1; continue
            k = i
            while k < len(row) and row[k]: k += 1
            velho.append(box(X0_ + i0_ + i + dx_, Z0_ + j + dz_, X0_ + i0_ + k + dx_, Z0_ + j + 1 + dz_)); i = k
velho = unary_union(velho).buffer(0.6).buffer(-0.6)
sobra = velho.difference(asf_todo.buffer(0.05))
calc_dentro = dentro.union(sobra).difference(asf_todo).difference(predios_ficam.buffer(0.05)).difference(ilhas)
calc_dentro = unary_union([g for g in poligonos(calc_dentro) if g.area > 1.0])
removidos_pol = unary_union([Polygon(p["pol"]) for p, _ in removidos]).difference(asf_todo).difference(calc_dentro)

# ===================================================================== 4. SINALIZAÇÃO HORIZONTAL
juncs_zona = unary_union([Point(j["p"]).buffer(j["raio"]) for j in JUNC])
def tracejar(lo, traco, espaco, larg, evitar):
    out = []; s = 0.0
    while s < lo.length - 0.2:
        seg = substring(lo, s, min(lo.length, s + traco))
        if seg.length > 0.2 and not seg.intersects(evitar): out.append(seg.buffer(larg / 2, cap_style="flat"))
        s += traco + espaco
    return out
def continua(lo, larg, evitar):
    g = lo.difference(evitar); return [g.buffer(larg / 2, cap_style="flat")] if not g.is_empty else []
GUIAS = asf_chao.boundary.union(unary_union([a_.boundary for a_ in asf_altas.values()])).buffer(0.6)   # perto da guia
perto = unary_union([Point(j["p"]).buffer(j["raio"] + 15.0) for j in JUNC if "rot" not in j])  # 15 m antes do cruzamento: contínua
branco, amarelo = [], []
LW = PV.LINHA_LARG
for v in vias:
    cl = v["classe"]; w = larg_pista(cl); ln = v["ln"]
    if ln.length < 4: continue
    evitar = juncs_zona.buffer(1.0).union(discos)
    def off(d):
        g = ln.offset_curve(d) if d else ln
        return g if not g.is_empty and g.geom_type == "LineString" else None
    bordo = w / 2 - 0.3
    for s in (-1, 1):                                           # linha de bordo (branca contínua): só onde há guia ao lado
        lo = off(s * bordo)
        if lo: branco += continua(lo.intersection(GUIAS), LW, evitar)
    if cl == "avenida":
        for s in (-1, 1):
            lo = off(s * (L_CANT / 2 + PV.FAIXA))               # LMS: entre as 2 faixas de cada pista
            if lo:
                branco += tracejar(lo, PV.TRACO, PV.ESPACO, LW, evitar.union(perto))   # LMS-2 tracejada
                g = lo.intersection(perto)
                if not g.is_empty: branco += continua(g, LW, evitar)                    # LMS-1 contínua junto ao cruzamento
            lo2 = off(s * (L_CANT / 2 + 0.3))                   # bordo junto ao canteiro
            if lo2: branco += continua(lo2.intersection(cant.boundary.buffer(0.6)), LW, evitar)
    elif cl in ("coletora", "coletora2"):
        for d in (-0.12, 0.12): amarelo += continua(off(d), LW, evitar) if off(d) else []   # LFO-3 dupla contínua
        if cl == "coletora2":                                   # 2+2: LMS-2 tracejada entre as faixas do mesmo sentido (±3,5 m)
            for s in (-1, 1):
                lo = off(s * PV.FAIXA)
                if lo: branco += tracejar(lo, PV.TRACO, PV.ESPACO, LW, evitar.union(perto))
    elif cl == "local":
        amarelo += tracejar(ln, PV.TRACO, PV.ESPACO, LW, evitar.union(perto))                # LFO-2 tracejada
        g = ln.intersection(perto)
        if not g.is_empty: amarelo += continua(g, LW, evitar)                           # LFO-1 contínua junto ao cruzamento
# faixa de pedestre (FTP-1, 4 m) + linha de retenção em cada perna; "dê a preferência" na rotatória
zebras, retencao, ldp = [], [], []
def ret(cx_, cy_, u, n, comp_u, comp_n):
    return Polygon([(cx_ - u[0] * comp_u / 2 - n[0] * comp_n / 2, cy_ - u[1] * comp_u / 2 - n[1] * comp_n / 2), (cx_ + u[0] * comp_u / 2 - n[0] * comp_n / 2, cy_ + u[1] * comp_u / 2 - n[1] * comp_n / 2),
                    (cx_ + u[0] * comp_u / 2 + n[0] * comp_n / 2, cy_ + u[1] * comp_u / 2 + n[1] * comp_n / 2), (cx_ - u[0] * comp_u / 2 + n[0] * comp_n / 2, cy_ - u[1] * comp_u / 2 + n[1] * comp_n / 2)])
SINAIS = []; FTPS = []; FTP_POL = []
ZONAS_FTP = []   # 19/10 (Eduardo): trecho de cada perna da faixa de pedestre até a linha de retenção — nenhuma linha longitudinal passa por cima
# 02/12/2026 (lote 01/12 item 9, Eduardo: "faixa de pedestre completamente torta, fora do lugar"): nos cruzamentos comuns a faixa
# saía do nó numa RETA pela corda nó->8 m (pernas_no). Em curva (canto do Arena_Anel, Praca_Anel, Perimetral) e em nó agrupado fora
# do eixo (Vila J021) ela ficava atravessada (até 38,8°) e não ligava uma calçada à outra. Agora, como o gerar_r1 (T25): o lugar é
# medido AO LONGO do eixo (s = t + sgn·(raio + 1 + FTP/2)), o centro fica NO eixo, a direção é a TANGENTE da rua ali; as duas pontas
# têm que encostar numa guia com calçada atrás e a tangente não pode girar mais de 2° nos 4 m da faixa — senão a faixa se afasta do nó
# de 0,5 em 0,5 m (até 20 m); sem lugar, a perna fica sem faixa (aviso no log). pe["u"] (rede do trânsito, semáforos, NavMesh) não muda.
CALC_FTP = calc_fora.union(calc_dentro); BORDA_ASF = asf_todo.boundary; LOG_FTP = []; FTP_INFO = []
def _s_ok(v, s): return v["fechada"] or 0.5 <= s <= v["ln"].length - 0.5
def _tang(v, s, d=0.5):
    ln = v["ln"]; L = ln.length
    if v["fechada"]: a, b = (s - d) % L, (s + d) % L
    else: a, b = max(0.0, s - d), min(L, s + d)
    pa, pb = ln.interpolate(a), ln.interpolate(b); dx, dy = pb.x - pa.x, pb.y - pa.y; l_ = math.hypot(dx, dy) or 1.0
    return dx / l_, dy / l_
def _pt(v, s): return v["ln"].interpolate(s % v["ln"].length if v["fechada"] else s)
def _via_estendida(v, sgn):
    """a faixa pode cair depois da ponta de uma via aberta (a rua segue com outro nome): junta a via que continua ali (ponta a
    <= 1 m, mesma direção) num eixo só. Devolve (via, deslocamento de s)."""
    if v["fechada"]: return v, 0.0
    cs = list(v["ln"].coords); L = v["ln"].length; fim = sgn > 0; ponta = cs[-1] if fim else cs[0]
    td = _tang(v, L - 1.0 if fim else 1.0); td = td if fim else (-td[0], -td[1])
    for v2 in vias:
        if v2 is v or v2["fechada"] or eh_elevada(v2) != eh_elevada(v): continue
        c2 = list(v2["ln"].coords)
        for cs2 in (c2, c2[::-1]):                                       # cs2 começa na ponta e sai dela
            if math.dist(cs2[0], ponta) > 1.0: continue
            l2 = LineString(cs2); q = l2.interpolate(min(1.0, l2.length)); dx, dy = q.x - cs2[0][0], q.y - cs2[0][1]; lq = math.hypot(dx, dy) or 1.0
            if (dx * td[0] + dy * td[1]) / lq < 0.9: continue
            if fim: return {"ln": LineString(cs + cs2[1:]), "fechada": False, "nome": v["nome"], "w_min": min(larg_pista(v["classe"]), larg_pista(v2["classe"]))}, 0.0
            pre = cs2[::-1]; ln_ = LineString(pre[:-1] + cs)
            return {"ln": ln_, "fechada": False, "nome": v["nome"], "w_min": min(larg_pista(v["classe"]), larg_pista(v2["classe"]))}, ln_.length - L
    return v, 0.0
def _ate_guia(p, n, lado, w, asf_):
    """distância do eixo até a guia, na perpendicular (0 se o eixo não está no asfalto)"""
    q = (p.x + n[0] * lado * (w / 2 + 3.5), p.y + n[1] * lado * (w / 2 + 3.5))
    g = LineString([(p.x, p.y), q]).intersection(asf_)
    for parte in getattr(g, "geoms", [g]):
        if parte.geom_type == "LineString" and not parte.is_empty and Point(parte.coords[0]).distance(p) < 1e-6: return parte.length
    return 0.0
def _ftp_ok(v, s, sgn, w, asf_, calc_):
    """(ok, d_menos, d_mais): trecho reto, e as duas pontas na guia (perpendicular do eixo) com calçada atrás"""
    if not (_s_ok(v, s - PV.FTP_LARG / 2) and _s_ok(v, s + PV.FTP_LARG / 2)): return False, w / 2, w / 2
    t1, t2 = _tang(v, s - PV.FTP_LARG / 2), _tang(v, s + PV.FTP_LARG / 2)
    if math.degrees(math.acos(max(-1.0, min(1.0, t1[0] * t2[0] + t1[1] * t2[1])))) > 2.0: return False, w / 2, w / 2   # trecho em curva
    p = _pt(v, s); t = _tang(v, s); u = (sgn * t[0], sgn * t[1]); n = (-u[1], u[0]); d = {}
    wmin = v.get("w_min", w)
    for lado in (1, -1):
        dl = _ate_guia(p, n, lado, w, asf_)
        if abs(dl - w / 2) < 0.35: dl = w / 2                                                                   # guia no lugar padrão
        if dl < wmin / 2 - 0.35 or dl > w / 2 + 3.0: return False, w / 2, w / 2                               # ponta no meio do asfalto
        pc = (p.x + n[0] * lado * dl, p.y + n[1] * lado * dl)
        atras = LineString([(pc[0] + n[0] * lado * 0.10, pc[1] + n[1] * lado * 0.10), (pc[0] + n[0] * lado * 1.60, pc[1] + n[1] * lado * 1.60)])
        if not atras.intersects(calc_): return False, w / 2, w / 2                                             # atrás da guia não há calçada
        d[lado] = dl
    pol_ = ret(p.x + n[0] * (d[1] - d[-1]) / 2, p.y + n[1] * (d[1] - d[-1]) / 2, u, n, PV.FTP_LARG, d[1] + d[-1])
    for j2 in JUNC:                                                                                             # nada dentro de um cruzamento
        if "rot" in j2 or math.dist(j2["p"], (p.x, p.y)) > j2["raio"] + 20.0: continue
        if pol_.intersection(Point(j2["p"]).buffer(max(j2["raio"] - 0.5, 0.5))).area > 0.01: return False, w / 2, w / 2
    return True, d[-1], d[1]
def lugar_ftp(j, pe, w):
    """(fx, fy, u, n, ok, d_menos, d_mais, via): centro NO eixo, direção = tangente da rua (u para fora do cruzamento); as listras vão
    de −d_menos a +d_mais (de guia a guia)"""
    v, off = _via_estendida(pe["via"], pe["sgn"]); sgn = pe["sgn"]; s0 = pe["t"] + off + sgn * (j["raio"] + 1.0 + PV.FTP_LARG / 2)
    q0 = _pt(v, s0) if _s_ok(v, s0) else Point(j["p"]); caixa = q0.buffer(w + 30.0)     # cobre os 20 m de deslize + a largura
    asf_ = asf_todo.intersection(caixa); calc_ = CALC_FTP.intersection(caixa)
    s = s0; ok, dm, dp = _ftp_ok(v, s, sgn, w, asf_, calc_)
    while not ok and abs(s - s0) < 20.0:
        s += sgn * 0.5; ok, dm, dp = _ftp_ok(v, s, sgn, w, asf_, calc_)
    if not ok: s = s0                                                    # retenção/placa ficam no lugar padrão; a perna fica sem faixa
    if not _s_ok(v, s): s = min(max(s, 0.0), v["ln"].length)
    p = _pt(v, s); t = _tang(v, s); u = (sgn * t[0], sgn * t[1])
    LOG_FTP.append({"j": [round(j["p"][0], 1), round(j["p"][1], 1)], "via": v["nome"], "sgn": sgn, "s": round(s, 2), "desliza": round(abs(s - s0), 2), "ok": ok, "d": [round(dm, 2), round(dp, 2)]})
    if not ok: print("faixa de pedestre: %s perto de (%.0f, %.0f) sem trecho reto com guia e calçada nas duas pontas -> sem faixa" % (v["nome"], j["p"][0], j["p"][1]))
    elif abs(s - s0) > 1e-6: print("faixa de pedestre: %s perto de (%.0f, %.0f) afastada %.1f m do lugar padrão" % (v["nome"], j["p"][0], j["p"][1], abs(s - s0)))
    return p.x, p.y, u, (-u[1], u[0]), ok, dm, dp, v
for j in JUNC:
    jp = j["p"]; ranks = [RANK[pe["via"]["classe"]] for pe in j["pernas"]]; rmax = max(ranks) if ranks else 0
    semaf = "rot" not in j and any(pe["via"]["classe"] == "avenida" for pe in j["pernas"]) and (any(pe["via"]["origem"] == "ligacao" and not pe["via"].get("riro") for pe in j["pernas"]) or sum(pe["via"]["classe"] == "avenida" for pe in j["pernas"]) >= 3)
    principal = None
    if "rot" not in j and not semaf:                           # via preferencial: maior classe; empate -> a mais longa
        principal = max(j["pernas"], key=lambda pe: (RANK[pe["via"]["classe"]], pe["via"]["ln"].length))["via"]
    # entroncamento em T: UMA faixa atravessando a via principal (a do lado de onde vem o tráfego que converge), não duas
    pular_ftp = set()
    if "rot" not in j and len(j["pernas"]) == 3:
        for a1 in range(3):
            for a2 in range(a1 + 1, 3):
                P1, P2 = j["pernas"][a1], j["pernas"][a2]
                if P1["via"] is P2["via"] and P1["u"][0] * P2["u"][0] + P1["u"][1] * P2["u"][1] < -0.9: pass
    for i_pe, pe in enumerate(j["pernas"]):
        v = pe["via"]; u = pe["u"]; n = (-u[1], u[0]); w = larg_pista(v["classe"])
        base = (pe["borda"] if "rot" in j else (jp[0] + u[0] * j["raio"], jp[1] + u[1] * j["raio"]))
        ok_f = True; u_rede, n_rede, base_rede = u, n, base                 # direção da rede (R-19 25 m adiante): não muda
        dm_f = dp_f = w / 2; via_f = v
        if "rot" not in j:                                                  # 02/12 (item 9): faixa no eixo, pela tangente da rua
            fx, fy, u, n, ok_f, dm_f, dp_f, via_f = lugar_ftp(j, pe, w)
            base = (fx - u[0] * (1.0 + PV.FTP_LARG / 2), fy - u[1] * (1.0 + PV.FTP_LARG / 2))     # retenção, zona e placa saem daqui
        else:
            fx, fy = base[0] + u[0] * (5.0 + PV.FTP_LARG / 2), base[1] + u[1] * (5.0 + PV.FTP_LARG / 2)
        # zona sem linhas longitudinais: da borda do cruzamento até depois da faixa de pedestre e da linha de retenção
        _ate = (1.0 + PV.FTP_LARG + PV.RETENCAO_RECUO + PV.RETENCAO_LARG + 0.3) if "rot" not in j else (5.0 + PV.FTP_LARG + 0.5)
        _ini = -1.0 if "rot" not in j else -0.5
        ZONAS_FTP.append(ret(base[0] + u[0] * (_ini + _ate) / 2, base[1] + u[1] * (_ini + _ate) / 2, u, n, _ate - _ini, w + 2.0))
        outro_cruz = any(math.dist((fx, fy), j2["p"]) < j2["raio"] + PV.FTP_LARG / 2 for j2 in JUNC if j2 is not j)
        repetida = any(math.dist((fx, fy), f2) < 6.0 and abs(u[0] * u2[0] + u[1] * u2[1]) > 0.9 for f2, u2 in FTPS)
        _off = (dp_f - dm_f) / 2                                       # 02/12 (item 9): de guia a guia (−dm_f … +dp_f)
        _faixa = ret(fx + n[0] * _off, fy + n[1] * _off, u, n, PV.FTP_LARG, dm_f + dp_f)   # a faixa inteira (no eixo da avenida fica o canteiro)
        no_asf = _faixa.intersection(asf_pista.union(unary_union(list(asf_altas.values())))).area > 0.4 * _faixa.area
        encosta = any(_faixa.buffer(0.5).intersects(f2) for f2 in FTP_POL)              # encostaria em outra faixa
        dentro_rot = "rot" not in j and _faixa.intersection(discos).area > 0.5            # dentro da pista de giro de rotatória
        if outro_cruz or repetida or encosta or dentro_rot or not no_asf or not ok_f or i_pe in pular_ftp: k = 1e9               # pula as listras desta perna
        else: FTPS.append(((fx, fy), u)); FTP_POL.append(_faixa); FTP_INFO.append({"via": via_f, "c": (fx, fy), "u": u, "w": w, "d": (dm_f, dp_f), "rot": "rot" in j}); k = -dm_f + 0.3
        while k < dp_f - 0.3:                                # listras de 0,40 m a cada 1,00 m, paralelas ao eixo
            zebras.append(ret(fx + n[0] * (k + PV.FTP_LISTRA / 2), fy + n[1] * (k + PV.FTP_LISTRA / 2), u, n, PV.FTP_LARG, PV.FTP_LISTRA))
            k += PV.FTP_LISTRA + PV.FTP_VAO
        # quem CHEGA ao cruzamento anda no sentido −u; a direita de quem anda em −u é o lado +n (n = u girado 90° anti-horário)
        mao = (n[0], n[1])
        if v["classe"] == "avenida": faixa_mao = (L_CANT / 2, w / 2)
        elif PV.CLASSES[v["classe"]]["dupla"]: faixa_mao = (0.1, w / 2 - 0.2)
        else: faixa_mao = (-w / 2 + 0.2, w / 2 - 0.2)
        meio = (faixa_mao[0] + faixa_mao[1]) / 2; comp = faixa_mao[1] - faixa_mao[0]
        if "rot" in j:
            lx_, ly_ = pe["borda"][0] + u[0] * 0.5 + mao[0] * meio, pe["borda"][1] + u[1] * 0.5 + mao[1] * meio
            ldp.append((lx_, ly_, u, mao, comp))
            SINAIS.append({"tipo": "R-2", "pos": [fx + u[0] * 3.0 + mao[0] * (w / 2 + 1.0), fy + u[1] * 3.0 + mao[1] * (w / 2 + 1.0)], "olha": [u[0], u[1]], "via": v["nome"]})
            continue
        rx, ry = fx + u[0] * (PV.FTP_LARG / 2 + PV.RETENCAO_RECUO + PV.RETENCAO_LARG / 2), fy + u[1] * (PV.FTP_LARG / 2 + PV.RETENCAO_RECUO + PV.RETENCAO_LARG / 2)
        retencao.append(ret(rx + mao[0] * meio, ry + mao[1] * meio, u, mao, PV.RETENCAO_LARG, comp))
        px_, py_ = rx + u[0] * 0.8 + mao[0] * (w / 2 + 1.0), ry + u[1] * 0.8 + mao[1] * (w / 2 + 1.0)
        z_ = z_em(v, (px_, py_))
        if semaf: SINAIS.append({"tipo": "semaforo", "pos": [px_, py_], "olha": [u[0], u[1]], "z": z_, "via": v["nome"]})
        elif v is not principal: SINAIS.append({"tipo": "R-1", "pos": [px_, py_], "olha": [u[0], u[1]], "z": z_, "via": v["nome"]})
        # R-19 de quem SAI do cruzamento por esta perna (anda +u, mão do lado +n), 25 m depois
        if v["ln"].length > 60:
            sx_, sy_ = base_rede[0] + u_rede[0] * 25 - n_rede[0] * (w / 2 + 1.0), base_rede[1] + u_rede[1] * 25 - n_rede[1] * (w / 2 + 1.0)   # quem SAI anda em +u: direita = −n
            SINAIS.append({"tipo": "R-19", "valor": PV.VEL[v["classe"]], "pos": [sx_, sy_], "olha": [-u_rede[0], -u_rede[1]], "z": z_em(v, (sx_, sy_)), "via": v["nome"]})
# 26/11/2026 (Eduardo, T10): "logo à frente da faixa de pedestres tem essas faixinhas ... você vai tirar todas elas" —
# a linha de "dê a preferência" (peças 0,40 x 0,50 m a cada 1,0 m) NÃO é mais desenhada. `ldp` fica só como registro das pernas.
_zonas = unary_union(ZONAS_FTP); _ftp = unary_union(FTP_POL).buffer(0.3)
_corte = _zonas.union(_ftp).buffer(0.05)
def _sem_tocos(g): return [p for p in poligonos(g) if p.area >= 0.35 or not p.intersects(_corte)]   # sobra CORTADA com menos de ~2 m sai (tracejado fica)
branco = _sem_tocos(unary_union(branco).difference(_zonas).difference(_ftp))
amarelo = _sem_tocos(unary_union(amarelo).difference(_zonas).difference(_ftp)) if amarelo else []
retencao = [r_ for r_ in retencao if not r_.buffer(1.0).intersects(_ftp)]   # cruzamentos colados: retenção de um caía na faixa do outro
marcas_b = unary_union(branco + zebras + retencao).intersection(asf_pista.union(unary_union(list(asf_altas.values()))))
marcas_a = unary_union(amarelo).intersection(asf_pista.union(unary_union(list(asf_altas.values())))) if amarelo else Polygon()
_vistos = set(); _filtrados = []                              # R-19: uma por rua e por sentido (a primeira depois de cruzamento)
for s_ in SINAIS:
    if s_["tipo"] == "R-19":
        k_ = (s_["via"], round(s_["olha"][0], 1), round(s_["olha"][1], 1))
        if k_ in _vistos: continue
        _vistos.add(k_)
    _filtrados.append(s_)
SINAIS = _filtrados
for s in SINAIS:
    s["pos"] = [round(s["pos"][0], 2), round(s["pos"][1], 2)]
    if "z" not in s: s["z"] = Z_ASF
print("sinais:", {t: sum(1 for s in SINAIS if s["tipo"] == t) for t in ("semaforo", "R-1", "R-2", "R-19")})

# ===================================================================== 5. MALHAS (cota = eixo mais próximo)
TODAS = vias
TREE_ALL = STRtree([v["ln"] for v in TODAS])
def z_via(v, x, y):
    p = Point(x, y)
    if v["origem"] == "avenida": return Z_ASF
    if v["origem"] == "ligacao":
        t = v["ln"].project(p) / max(v["ln"].length, 1e-6); return v["zs"][0] + (v["zs"][-1] - v["zs"][0]) * min(1.0, t * 1.6)   # rampa na 1ª parte
    return max(z_em(v, (x, y)), Z_ASF)                       # nunca abaixo do asfalto padrão (Arena estava em 0,00: z-fight)
CHAO = [v for v in vias if not eh_elevada(v)]
TREE_CHAO = STRtree([v["ln"] for v in CHAO])
def z_ponto(x, y):
    """chão (07/10, Eduardo: calçadas quebradas): mistura contínua das ruas próximas — peso 1/(d+0,4)^3 pela distância até a borda
    da pista de cada uma, até 10 m. Antes era a rua mais próxima: onde duas ruas de alturas diferentes se encontravam, a calçada
    dava degrau e abria fresta."""
    p = Point(x, y)
    if discos.contains(p): return Z_ASF
    soma = pesos = 0.0
    for k in TREE_CHAO.query(p.buffer(25.0)):
        v = CHAO[k]; d = max(0.0, v["ln"].distance(p) - larg_pista(v["classe"]) / 2)
        if d > 10.0: continue
        w = 1.0 / (d + 0.4) ** 3; soma += w * z_via(v, x, y); pesos += w
    return soma / pesos if pesos > 0 else Z_ASF
import shapely
def em_celulas(g, lado=4.0):
    """corta o polígono numa grade de lado x lado: triângulos pequenos, a altura acompanha a rua em todo ponto (07/10: triângulos
    longos do earcut ligavam a rua da Laje Nova, a 0,25, à ponta da rampa, a 0,02, e o asfalto afundava no meio)"""
    out = []
    for p in poligonos(g):
        x0, y0, x1, y1 = p.bounds
        xs = np.arange(np.floor(x0 / lado) * lado, x1 + lado, lado); ys = np.arange(np.floor(y0 / lado) * lado, y1 + lado, lado)
        cel = shapely.box(*np.meshgrid(xs[:-1], ys[:-1]), *np.meshgrid(xs[1:], ys[1:]))
        cel = cel.ravel(); cel = cel[shapely.intersects(cel, p)]
        for q in shapely.intersection(cel, p):
            out += [r for r in poligonos(q) if r.geom_type == "Polygon" and r.area > 1e-4]
    return out
Z_CHAO_REBAIXO = 0.10      # grama/chão ao lado da guia: 10 cm abaixo do asfalto da rua (Chao_grama_cidade_rebaixado)
PROF_SAIA = 0.60           # 01/12/2026 (bug 5): a parede desce pelo menos isto abaixo do topo (cobre o chão que cai em morro)
def malha(g, dz, parede=False, guia=None, zfun=z_ponto):
    V, T = [], []
    if not g.is_empty and parede:                      # paredes (guia) seguem o contorno inteiro
        # 01/12/2026 (bug 5, "meio-fio sem lateral, tudo aberto"): o anel do shapely vem do GEOS com a casca no sentido horário
        # e os furos no anti-horário -> a parede (V = topo0, topo1, base1, base0; T = (b, b+2, b+1), face à direita da aresta)
        # ficava com a face visível para DENTRO da peça (100 % das paredes de Calcadas/Canteiros/Ilhas no malha.json).
        # orient(p, 1.0): casca anti-horária e furos horários -> a peça fica sempre à esquerda da aresta e a face aponta para FORA.
        # O contorno é o da peça INTEIRA (antes da grade de 4 m do em_celulas): onde a grade corta a peça não há parede (é o
        # meio do piso) e onde a peça termina (recorte por prédio, rampa, outra peça) a parede fecha a ponta.
        # Base: chão amostrado 30 cm fora da borda (rua - 10 cm de rebaixo da grama) - 5 cm, e nunca menos que PROF_SAIA abaixo
        # do topo (no morro o chão cai e a base fixa em -0,08 deixava fresta embaixo da guia).
        for p in poligonos(g.segmentize(2.0)):
            p = orient(p, 1.0)
            for a in [np.array(p.exterior.coords[:-1])] + [np.array(h.coords[:-1]) for h in p.interiors]:
                n = len(a)
                for i in range(n):
                    p0, p1 = a[i], a[(i + 1) % n]; b = len(V)
                    z0_, z1_ = zfun(p0[0], p0[1]) + dz, zfun(p1[0], p1[1]) + dz
                    d_ = p1 - p0; L_ = math.hypot(d_[0], d_[1]) or 1.0; fx_, fy_ = d_[1] / L_ * 0.3, -d_[0] / L_ * 0.3   # 30 cm para fora (direita da aresta)
                    def base(q, z_):
                        if z_ >= 1.5: return z_ - guia                                  # rua elevada da Laje Nova: guia sobre o tabuleiro
                        chao_ = z_ponto(q[0] + fx_, q[1] + fy_) - Z_CHAO_REBAIXO
                        return min(z_ - guia, Z_ASF - 0.10, chao_ - 0.05, z_ - PROF_SAIA)
                    b0_, b1_ = base(p0, z0_), base(p1, z1_)
                    V += [(float(p0[0]), float(p0[1]), z0_), (float(p1[0]), float(p1[1]), z1_), (float(p1[0]), float(p1[1]), b1_), (float(p0[0]), float(p0[1]), b0_)]
                    T += [(b, b + 2, b + 1), (b, b + 3, b + 2)]
    parede = False
    g = MultiPolygon(em_celulas(g)) if not g.is_empty else g
    for p in poligonos(g):
        if p.geom_type != "Polygon" or p.area < 1e-7: continue
        aneis = [np.array(p.exterior.coords[:-1])] + [np.array(h.coords[:-1]) for h in p.interiors]
        pts = np.vstack(aneis); fins = np.cumsum([len(a) for a in aneis]).astype(np.uint32)
        tri = earcut.triangulate_float64(pts, fins).reshape(-1, 3)
        b = len(V); V += [(float(x), float(y), zfun(x, y) + dz) for x, y in pts]; T += [tuple(int(b + t) for t in tr) for tr in tri]
        if parede:
            for a in aneis:
                n = len(a)
                for i in range(n):
                    p0, p1 = a[i], a[(i + 1) % n]; b = len(V)
                    z0_, z1_ = zfun(p0[0], p0[1]) + dz, zfun(p1[0], p1[1]) + dz
                    V += [(float(p0[0]), float(p0[1]), z0_), (float(p1[0]), float(p1[1]), z1_), (float(p1[0]), float(p1[1]), z1_ - guia), (float(p0[0]), float(p0[1]), z0_ - guia)]
                    T += [(b, b + 2, b + 1), (b, b + 3, b + 2)]
    return {"v": V, "t": T}
# quadras novas, prédios novos, praças e parques nos vazios (como antes)
import random as _rnd; _rnd.seed(11)
corr_altas = {id(v): pecas[id(v)].buffer(PV.CLASSES[v["classe"]]["calcada"], join_style="round").difference(asf_todo).difference(predios_ficam.buffer(0.05)) for v in altas}
_tomado = None
for v in sorted(altas, key=lambda v: "Rampa" in v["nome"]):
    g = corr_altas[id(v)]
    if _tomado is not None: g = g.difference(_tomado)
    corr_altas[id(v)] = g; _tomado = g if _tomado is None else _tomado.union(g)
calc = calc_fora.union(calc_dentro)
if corr_altas: calc = calc.difference(unary_union([g for g in corr_altas.values()]).buffer(0.05))
calc = unary_union([g for g in poligonos(calc.buffer(0.25, join_style="mitre").buffer(-0.25, join_style="mitre").intersection(calc.buffer(0.25))) if g.area > 0.5])
# 08/10 (Eduardo #2, "calçada quebrada"): o lote encosta EXATAMENTE na calçada (antes ficava 30 cm afastado, com grama/canaleta
# aparecendo na fresta) e usa a mesma altura dela (antes era plano 2 cm abaixo: degrau variável)
quadras = unary_union(vazios).difference(asf_todo.union(calc)) if vazios else Polygon()
lotes = [q for q in poligonos(quadras) if q.area > 300]
predios = []; ocup = []; CASAS = []      # casas: centro, direção da frente (para a rua), largura (frente) e profundidade
for q in lotes:
    qi = q.buffer(-0.5)
    if qi.is_empty or qi.geom_type != "Polygon": continue
    anel = qi.exterior; s_ = 0.0; L_ = anel.length
    while s_ < L_ - 9:
        w = _rnd.choice((8.0, 9.0, 10.0, 12.0)); p0 = anel.interpolate(s_); p1 = anel.interpolate(min(L_, s_ + w))
        ux, uy = p1.x - p0.x, p1.y - p0.y; Lw = math.hypot(ux, uy) or 1; ux, uy = ux / Lw, uy / Lw; nx, ny = -uy, ux
        if not q.contains(Point(p0.x + nx * 3 + ux * w / 2, p0.y + ny * 3 + uy * w / 2)): nx, ny = uy, -ux
        prof = _rnd.choice((10.0, 12.0, 14.0))
        pol = Polygon([(p0.x, p0.y), (p0.x + ux * w, p0.y + uy * w), (p0.x + ux * w + nx * prof, p0.y + uy * w + ny * prof), (p0.x + nx * prof, p0.y + ny * prof)]).buffer(-0.4, join_style="mitre")
        if not pol.is_empty and q.contains(pol) and not any(pol.intersects(o) for o in ocup):   # 08/10: todas (só as últimas 40 deixava a esquina do lote cruzar casas: 312 x 361)
            ocup.append(pol); predios.append((pol, _rnd.choice((2, 2, 3, 3, 4)), _rnd.randrange(8)))
            CASAS.append([round(p0.x + ux * w / 2 + nx * prof / 2, 3), round(p0.y + uy * w / 2 + ny * prof / 2, 3), round(-nx, 4), round(-ny, 4), round(w - 0.8, 2), round(prof - 0.8, 2)])
        s_ += w + _rnd.choice((0.0, 0.0, 2.0))
# casas de frente para o trecho elevado de uma rampa (> 1 m) saem: dariam de cara com o muro de arrimo
if RAMPAS:
    _fica = []
    for k_, (pol_, _a, _b) in enumerate(predios):
        tira = False
        for v in RAMPAS:
            pp = v["ln"].interpolate(v["ln"].project(pol_.centroid))
            if pol_.distance(v["ln"]) < larg_pista(v["classe"]) / 2 + PV.CLASSES[v["classe"]]["calcada"] + 4.0 and z_em(v, (pp.x, pp.y)) > 1.0: tira = True; break
        _fica.append(not tira)
    print("casas tiradas da frente das rampas:", _fica.count(False))
    predios = [x for x, f_ in zip(predios, _fica) if f_]; CASAS = [x for x, f_ in zip(CASAS, _fica) if f_]
com_predio = unary_union([p for p, _, _ in predios]) if predios else Polygon()
pracas = unary_union([q for q in lotes if not q.intersects(com_predio)] + [g.difference(asf_todo.union(calc)) for g in vazios_todos if g.area <= 1500])
pracas = unary_union([g for g in poligonos(pracas) if g.area > 40])
lotes = [q for q in lotes if q.intersects(com_predio)]; quadras = unary_union(lotes) if lotes else Polygon()
parques = unary_union([g for g in poligonos(pracas) if g.area > 3000]); pracas = unary_union([g for g in poligonos(pracas) if g.area <= 3000])
trilhas = unary_union([g.buffer(-4.0).exterior.buffer(1.25) for g in poligonos(parques) if not g.buffer(-4.0).is_empty and g.buffer(-4.0).geom_type == "Polygon"]).intersection(parques) if not parques.is_empty else Polygon()
arv = []
for g in poligonos(parques):
    x0, y0, x1, y1 = g.bounds; yy = y0 + 8
    while yy < y1 - 6:
        xx = x0 + 8
        while xx < x1 - 6:
            px_, py_ = xx + _rnd.uniform(-3, 3), yy + _rnd.uniform(-3, 3)
            if math.sin(px_ / 23.0) * math.cos(py_ / 17.0) + 0.4 * math.sin((px_ + py_) / 11.0) > 0.15 and g.buffer(-7.0).contains(Point(px_, py_)): arv.append([round(px_, 2), round(py_, 2)])
            xx += 9
        yy += 9
for g in poligonos(pracas):
    x0, y0, x1, y1 = g.bounds; yy = y0 + 6
    while yy < y1 - 3:
        xx = x0 + 6
        while xx < x1 - 3:
            if g.buffer(-3.0).contains(Point(xx, yy)): arv.append([round(xx, 2), round(yy, 2)])
            xx += 12
        yy += 12
for v in vias:                                                 # árvores nos canteiros a cada 14 m
    if v["classe"] != "avenida": continue
    s = 7.0
    while s < v["ln"].length - 7:
        p = v["ln"].interpolate(s)
        if cant.buffer(-0.5).contains(p): arv.append([round(p.x, 2), round(p.y, 2)])
        s += 14.0
arv += [[round(c.x, 2), round(c.y, 2)] for c, r in rot]
def caixas(lista):
    V, T = [], []
    for pol, and_, cor in lista:
        cs = list(pol.exterior.coords)[:-1]; h = and_ * 3.0; b = len(V)
        V += [(x, y, Z_CALC) for x, y in cs] + [(x, y, Z_CALC + h) for x, y in cs]; n = len(cs)
        T += [(b + n, b + n + 1, b + n + 2), (b + n, b + n + 2, b + n + 3)]
        for i in range(n): j = (i + 1) % n; T += [(b + i, b + j, b + n + j), (b + i, b + n + j, b + n + i)]
    return {"v": V, "t": T}
plano = lambda x, y: 0.0
saida = {
    "Asfalto": dict(malha(asf_pista, Z_ASF - Z_ASF), mat="asfalto"),
    "Calcadas": dict(malha(calc, Z_CALC - Z_ASF, parede=True, guia=PV.GUIA_ALTURA + 0.05), mat="calcada"),
    "Canteiros_centrais": dict(malha(cant, Z_CALC - Z_ASF, parede=True, guia=PV.GUIA_ALTURA), mat="grama_canteiro"),
    "Ilhas_rotatorias": dict(malha(ilhas, Z_CALC - Z_ASF, parede=True, guia=PV.GUIA_ALTURA), mat="grama_canteiro"),
    "Sinalizacao_branca": dict(malha(marcas_b, Z_MARCA - Z_ASF), mat="tinta_branca"),
    "Sinalizacao_amarela": dict(malha(marcas_a, Z_MARCA - Z_ASF + 0.001), mat="tinta_amarela"),
    # 01/12/2026 (bug 5): toda peça elevada (~13 cm acima da rua) tem parede no contorno — antes só o topo, com a borda nua
    # (dava para ver por baixo). O exportar_malha_unity.py põe as faces verticais na submalha 1 (material da guia).
    "Lotes_predios_removidos": dict(malha(removidos_pol, Z_CALC - Z_ASF - 0.01, parede=True, guia=PV.GUIA_ALTURA + 0.05), mat="lote"),
    "Quadras_novas_lotes": dict(malha(quadras, Z_CALC - Z_ASF, parede=True, guia=PV.GUIA_ALTURA + 0.05), mat="lote"),          # mesma cota da calçada, encostado nela
    "Pracas_novas": dict(malha(pracas, Z_CALC - Z_ASF, parede=True, guia=PV.GUIA_ALTURA + 0.05), mat="calcada"),
    "Parques_novos": dict(malha(parques.difference(trilhas), Z_CALC - Z_ASF - 0.03, parede=True, guia=PV.GUIA_ALTURA + 0.05), mat="grama_canteiro"),   # gramado 3 cm abaixo da calçada
    "Parques_trilhas": dict(malha(trilhas, Z_CALC - Z_ASF, parede=True, guia=PV.GUIA_ALTURA + 0.05), mat="calcada"),
    "Predios_novos": dict(caixas(predios), mat="predio"),
}
def z_alta_fun(v):
    """cota contínua da rua elevada: média (peso 1/(d+0,5)^4) dos pontos do eixo a cada 1 m num raio de 8 m — sem salto quando a
    projeção no eixo pula de um trecho para outro numa curva"""
    ln = v["ln"]; n = max(2, int(ln.length) + 1)
    pts = np.array([[ln.interpolate(i * ln.length / (n - 1)).x, ln.interpolate(i * ln.length / (n - 1)).y] for i in range(n)])
    zs = np.array([z_em(v, tuple(q)) for q in pts])
    def f(x, y):
        # pontas (10 m): cota exata do eixo projetado — a média puxaria a ponta para a cota da rampa e deixaria um degrau na rua
        t = ln.project(Point(x, y)); zp = z_em(v, (x, y))
        if t < 10.0 or t > ln.length - 10.0:
            a_ = min(t, ln.length - t) / 10.0
        else: a_ = 1.0
        d = np.hypot(pts[:, 0] - x, pts[:, 1] - y); m = d < 8.0
        zi = float(zs[np.argmin(d)]) if not m.any() else float(((1.0 / (d[m] + 0.5) ** 4) * zs[m]).sum() / (1.0 / (d[m] + 0.5) ** 4).sum())
        a_ = max(0.0, min(1.0, a_)) ** 2
        return zp * (1 - a_) + zi * a_
    return f
def z_pe_rampa(v, f):
    """concordância no pé da rampa: na divisa com o asfalto da rua a cota é a da rua; sobe suave (smoothstep) em 5 m"""
    pe = PE_RAMPA[id(v)]
    if pe is None or pe.is_empty: return f
    from shapely.prepared import prep
    def g(x, y):
        z = f(x, y); d = pe.distance(Point(x, y))
        if d >= 5.0: return z
        zr = z_ponto(x, y); t = d / 5.0; t = t * t * (3 - 2 * t); return zr + (z - zr) * t
    return g
FZ = {}
for v in altas:                                                # ruas elevadas da Laje Nova: malha própria na cota do eixo
    _fa = z_alta_fun(v)
    fz = z_pe_rampa(v, lambda x, y, _fa=_fa: _fa(x, y) + Z_ASF)   # +2 cm como as ruas do chão: o piso do patamar fica embaixo (sem z-fight)
    FZ[id(v)] = fz
    saida["Asfalto_" + v["nome"]] = dict(malha(asf_altas[id(v)], 0.0, zfun=fz), mat="asfalto")
    if not corr_altas[id(v)].is_empty:
        saida["Calcada_" + v["nome"]] = dict(malha(corr_altas[id(v)], Z_CALC - Z_ASF, parede=True, guia=PV.GUIA_ALTURA + 0.05, zfun=fz), mat="calcada")
if RAMPAS:
    _deck = {id(v): asf_altas[id(v)].union(corr_altas[id(v)]) for v in RAMPAS}
    saida["Rampa_muros"] = dict(muros(RAMPAS, _deck, chao, _LNbox, lambda v: FZ[id(v)], z_ponto, Z_CALC - Z_ASF, PV.GUIA_ALTURA + 0.05), mat="muro")
    print("muros das rampas:", len(saida["Rampa_muros"]["t"]), "triângulos")
saida["_arvores"] = arv
saida["_casas"] = CASAS
# cruzamentos COM SEMÁFORO no formato do rotas_cidade.json (Semaforos.cs / Motorista): centro, raio, braços (dir saindo, largura)
CRUZ_SEM = []
for j in JUNC:
    if "rot" in j: continue
    sem_ = any(pe["via"]["classe"] == "avenida" for pe in j["pernas"]) and (any(pe["via"]["origem"] == "ligacao" and not pe["via"].get("riro") for pe in j["pernas"]) or sum(pe["via"]["classe"] == "avenida" for pe in j["pernas"]) >= 3)
    if not sem_: continue
    CRUZ_SEM.append({"c": [round(j["p"][0], 2), Z_ASF, round(j["p"][1], 2)], "r": round(j["raio"], 2),
                     "bracos": [{"dir": [round(pe["u"][0], 4), round(pe["u"][1], 4)], "larg": round(larg_pista(pe["via"]["classe"]), 2)} for pe in j["pernas"]]})
saida["_cruz_semaforo"] = CRUZ_SEM
print("cruzamentos com semáforo:", len(CRUZ_SEM))
saida["_sinais"] = SINAIS
saida["_predios_removidos"] = [[p["nome"], p["bairro"], nm] for p, nm in removidos]
saida["_predios_recuados"] = [[p["nome"], p["bairro"], nm, dx, dy] for p, nm, dx, dy in movidos]
saida["_predios_recuados_pol"] = [[list(map(lambda c: round(c, 3), q)) for q in pols[p["nome"]].exterior.coords] for p, _, _, _ in movidos]
saida["_predios_recuados_orig"] = [p["pol"] for p, _, _, _ in movidos]
saida["_bairros_novos"] = BN; saida["_bairros_hoje"] = BH; saida["_semaforos"] = [s["pos"] for s in SINAIS if s["tipo"] == "semaforo"]
saida["_eixos"] = [{"nome": v["nome"], "classe": v["classe"], "pts": [list(map(lambda c: round(c, 3), q)) for q in v["ln"].coords], "z0": v["zs"][0], "z1": v["zs"][-1]} for v in vias]
inv = calc.intersection(asf_todo).area
print("asfalto %.0f m², calçada %.0f m² (dentro dos bairros %.0f), canteiro %.0f m², marcas brancas %.0f m², amarelas %.0f m²"
      % (asf_pista.area, calc.area, calc_dentro.area, cant.area, marcas_b.area, marcas_a.area if not marcas_a.is_empty else 0))
print("calçada sobre asfalto: %.3f m² | prédios removidos: %d" % (inv, len(removidos)))
from collections import Counter
print("removidos por bairro:", Counter(p["bairro"] for p, _ in removidos), [p["nome"] for p, _ in removidos][:40])
print("recuados:", [(p["nome"], nm, dx, dy) for p, nm, dx, dy in movidos])
for k, m in saida.items():
    if not k.startswith("_"): print(" ", k, len(m["v"]), "vértices")
# ---- 02/12/2026 (lote 01/12 item 9): auditor que BARRA faixa de pedestre torta. Cada faixa dos cruzamentos comuns: listras paralelas
# à rua (≤ 1°), centro no eixo (≤ 0,2 m), as duas pontas numa guia (≤ 0,35 m) com calçada atrás, nada dentro da área de um cruzamento.
# Falhou uma -> nada é gravado (malha.json, trafego_rede.json) e o gerador sai com erro.
_falhas_ftp = []
_discos_j = [(Point(j2["p"]).buffer(max(j2["raio"] - 0.5, 0.5)), j2) for j2 in JUNC if "rot" not in j2]
for fi in FTP_INFO:
    if fi["rot"]: continue
    v = fi["via"]; c = Point(fi["c"]); u = fi["u"]; w = fi["w"]; n = (-u[1], u[0])
    t = _tang(v, v["ln"].project(c)); ang = math.degrees(math.acos(min(1.0, abs(u[0] * t[0] + u[1] * t[1]))))
    d_eixo = v["ln"].distance(c); cx_, cy_ = fi["c"]; caixa = c.buffer(w + 5.0)
    borda = BORDA_ASF.intersection(caixa); calc_ = CALC_FTP.intersection(caixa); pontas = True
    dm_, dp_ = fi["d"]
    for lado, dl in ((1, dp_), (-1, dm_)):
        pc = (cx_ + n[0] * lado * dl, cy_ + n[1] * lado * dl)
        atras = LineString([(pc[0] + n[0] * lado * 0.10, pc[1] + n[1] * lado * 0.10), (pc[0] + n[0] * lado * 1.60, pc[1] + n[1] * lado * 1.60)])
        if borda.distance(Point(pc)) > 0.35 or not atras.intersects(calc_): pontas = False
    pol_ = ret(cx_ + n[0] * (dp_ - dm_) / 2, cy_ + n[1] * (dp_ - dm_) / 2, u, n, PV.FTP_LARG, dm_ + dp_)
    no_cruz = [j2["p"] for dj, j2 in _discos_j if pol_.intersection(dj).area > 0.01]
    if ang > 1.0 or d_eixo > 0.2 or not pontas or no_cruz:
        _falhas_ftp.append((v["nome"], [round(cx_, 1), round(cy_, 1)], round(ang, 2), round(d_eixo, 2), pontas, no_cruz))
print("auditor das faixas de pedestre: %d faixas de cruzamento comum, %d fora da regra" % (sum(1 for f in FTP_INFO if not f["rot"]), len(_falhas_ftp)))
if _falhas_ftp:
    for f_ in _falhas_ftp: print("   FAIXA FORA DA REGRA (via, centro, ângulo°, dist. eixo m, pontas na guia, dentro de cruzamento):", f_)
    sys.exit(1)
json.dump(saida, open(os.path.join(PASTA, "malha.json"), "w"))
# ---- auditoria: cruzamentos em degrau (T dos dois lados da mesma via, desencontrados 2–30 m) e faixas de pedestre
deg = []
TS = [j for j in JUNC if "rot" not in j and len(j["pernas"]) == 3]
for a_i, a in enumerate(TS):
    for b in TS[a_i + 1:]:
        d_ = math.dist(a["p"], b["p"])
        if d_ < 2 or d_ > 50: continue
        vias_a = {id(pe["via"]) for pe in a["pernas"]}; vias_b = {id(pe["via"]) for pe in b["pernas"]}
        comum = vias_a & vias_b
        if not comum: continue
        v_ = next(pe["via"] for pe in a["pernas"] if id(pe["via"]) in comum)
        ta, tb = v_["ln"].project(Point(a["p"])), v_["ln"].project(Point(b["p"]))
        def terceira(j_):
            pe_ = [pe for pe in j_["pernas"] if id(pe["via"]) not in comum]; return pe_[0]["u"] if pe_ else None
        ua, ub = terceira(a), terceira(b)
        if ua is None or ub is None or ua[0] * ub[0] + ua[1] * ub[1] > -0.8: continue
        if 2.0 < abs(ta - tb) < 30.0: deg.append((round(abs(ta - tb), 1), v_["nome"], [round(c, 1) for c in a["p"]], [round(c, 1) for c in b["p"]]))
print("cruzamentos em degrau:", len(deg)); [print("  ", x) for x in sorted(deg)]
print("faixas de pedestre:", len(FTPS))
json.dump(deg, open(os.path.join(PASTA, "degraus.json"), "w"))
perto_ftp = [(round(math.dist(a[0], b[0]), 1), [round(c, 1) for c in a[0]]) for i_, a in enumerate(FTPS) for b in FTPS[i_ + 1:] if math.dist(a[0], b[0]) < 20 and abs(a[1][0] * b[1][0] + a[1][1] * b[1][1]) > 0.9]
print("faixas de pedestre a menos de 20 m de outra na mesma direção:", len(perto_ftp), sorted(perto_ftp)[:30])
# ---- rede para o trânsito (07/10/2026): ruas, cruzamentos, rotatórias — tools/malha/unity/trafego_rede.json (rede_trafego.py)
_idx = {id(v): i for i, v in enumerate(vias)}
_vias_out = []
for v in vias:
    _vias_out.append({"nome": v["nome"], "classe": v["classe"], "pts": [[round(c, 3) for c in q] for q in v["ln"].coords],
                      "fechada": bool(v.get("fechada")), "mao_unica": v["classe"] == "mao_unica", "larg": larg_pista(v["classe"]),
                      "canteiro": PV.CLASSES[v["classe"]]["canteiro"], "faixas": PV.CLASSES[v["classe"]]["faixas"], "elevada": eh_elevada(v)})
_j_out = []
for j in JUNC:
    sem_ = "rot" not in j and any(pe["via"]["classe"] == "avenida" for pe in j["pernas"]) and (any(pe["via"]["origem"] == "ligacao" and not pe["via"].get("riro") for pe in j["pernas"]) or sum(pe["via"]["classe"] == "avenida" for pe in j["pernas"]) >= 3)
    canteiro_aberto = "rot" in j or not any(pe["via"]["classe"] == "avenida" for pe in j["pernas"]) or (j.get("p") is not None and cortes.contains(Point(j["p"])))
    _j_out.append({"p": [round(j["p"][0], 3), round(j["p"][1], 3)], "raio": round(j["raio"], 2), "rot": j.get("rot"), "semaforo": sem_, "cruzar": bool(canteiro_aberto),
                   "pernas": [{"via": _idx[id(pe["via"])], "u": [round(pe["u"][0], 4), round(pe["u"][1], 4)], "borda": [round(c, 3) for c in pe["borda"]] if "borda" in pe else None} for pe in j["pernas"]]})
json.dump({"vias": _vias_out, "juncoes": _j_out}, open(os.path.join(PASTA, "unity", "trafego_rede.json"), "w"))
print("rede de trânsito:", len(_vias_out), "vias,", len(_j_out), "junções")
