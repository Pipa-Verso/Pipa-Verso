# Geometria da malha viária aprovada (07/10/2026) a partir de tools/malha/rede.json (planta_viaria.py).
# Regra do Eduardo: NENHUMA calçada dentro de cruzamento. Por construção:
#   asfalto  = união de todas as vias e rotatórias (cruzamento = asfalto contínuo), quinas internas arredondadas (guia R 6 m)
#   calçada  = faixa de 5 m em volta do asfalto − asfalto − ilhas − bairros  (nunca cobre asfalto)
#   canteiro = faixa de 4 m no eixo das avenidas − 5 m em volta de qualquer outra via/rotatória (abre nos cruzamentos)
#   faixas de pedestre no ASFALTO, na boca de cada cruzamento; tracejado das faixas de rolamento fora dos cruzamentos.
# Saída: tools/malha/malha.json — malhas (vértices x, y, z no referencial do Blender: x = leste, y = norte) prontas para o Blender.
import json, math, os
import numpy as np
import mapbox_earcut as earcut
from shapely.geometry import LineString, Point, Polygon, MultiPolygon, box
from shapely.ops import unary_union
PASTA = os.path.dirname(os.path.abspath(__file__))
R = json.load(open(os.path.join(PASTA, "rede.json"), encoding="utf-8"))
L_AV, L_CANT, L_RUA, CALC, GUIA = 18.0, 4.0, 9.0, 5.0, 6.0          # avenida: 2 x 7 m + canteiro 4 m; rua: 9 m
Z_ASF, Z_CALC, Z_MARCA = 0.02, 0.15, 0.026
vias = []
for v in R["vias"]:                                             # da planta: só as AVENIDAS; as ligações são refeitas abaixo
    if not v["dupla"]: continue
    ln = LineString(v["pts"]).simplify(0.01)
    if ln.length < 1: continue
    vias.append({"ln": ln, "larg": L_AV, "dupla": True, "nome": v["nome"], "y0": Z_ASF})
rot = [(Point(r["c"]), r["r"]) for r in R["rotatorias"]]
BN = R["bairros_novos"]; BH = R["bairros_hoje"]
bairros = [box(b[0], b[2], b[1], b[3]) for b in BN.values()]
# ---- ligações (07/10, Eduardo: "conectar todas as ruas perfeitamente, sem espaçamentos de sobra"): cada uma nasce na borda
#      exata do asfalto da rua do bairro (mesma direção e largura) e vai reta até entrar 2 m na avenida/rotatória
PT = json.load(open(os.path.join(PASTA, "pontas.json"), encoding="utf-8"))
def centro_novo(n): b = BN[n]; return ((b[0] + b[1]) / 2, (b[2] + b[3]) / 2)
pontas = []                                                     # (bairro, ponto, direção, largura, altura)
for n, lst in PT.items():
    for q in lst: pontas.append((n, q["novo"], q["dir"], max(7.0, q["larg"]), q["y"]))
INT = json.load(open(os.path.join(PASTA, "internas.json"), encoding="utf-8"))
inicio_int = [tuple(r_["pts"][0]) for r_ in INT["ruas"]] + [tuple(r_["pts"][-1]) for r_ in INT["ruas"]]
pontas = [q for q in pontas if not (q[0] in ("Laje Nova", "Centro") and min(math.dist(q[1], t) for t in inicio_int) < 12.0)]   # resolvidas por dentro

cx, cz = centro_novo("Parque Solto")                            # Parque: saídas do gerador, da borda de fora do anel (±167 x ±117)
for lado, pos in [("S", -90.0), ("S", 100.0), ("W", -10.0), ("W", 60.0), ("E", -40.0), ("E", 50.0), ("N", -110.0), ("N", 30.0), ("N", 100.0)]:
    d = {"N": (0, 1), "S": (0, -1), "E": (1, 0), "W": (-1, 0)}[lado]
    p = (cx + (pos if lado in "NS" else d[0] * 167.0), cz + (pos if lado in "EW" else d[1] * 117.0))
    pontas.append(("Parque Solto", p, d, 12.0, Z_ASF))
ax0, ax1, az0, az1 = BN["Arena"]                                 # Arena: do anel (4 m dentro da borda) para os 4 lados
for p, d in [((ax0 + 4, (az0 + az1) / 2), (-1, 0)), ((ax1 - 4, (az0 + az1) / 2), (1, 0)), (((ax0 + ax1) / 2, az0 + 4), (0, -1))]:
    pontas.append(("Arena", p, d, 10.0, Z_ASF))
# norte da Arena (07/10): principal ALINHADO com a Av. Central do Centro (cruzamento único, sem degrau; anel da Arena medido na
# ortofoto: asfalto de z 150 a 164 em x 369,2); a saída antiga do Unity em x 338,2 fica só entra/sai à direita
_cxC = (BN["Centro"][0] + BN["Centro"][1]) / 2 - 1.82
pontas.append(("Arena", (_cxC, 161.0), (0, 1), 12.0, Z_ASF))                 # anel da Arena em x 369,2: asfalto de z 150 a 163 (ortofoto)
pontas.append(("Arena", (338.2, 158.0), (0, 1), 8.0, Z_ASF, "fixo"))          # em x 338,2: calçada 161–164, anel 148–160
cx, cz = centro_novo("Centro")                                   # Centro: bulevares (L e O) e Av. Central (N e S), da borda
# principais saem da BORDA DE FORA DO ANEL (atravessam a calçada do Centro) e têm a largura TODA da via de dentro (07/10):
# bulevar = 3 pistas + 2 canteiros, y 18,72..52,0 (33,3 m); Av. Central x −10,92..7,28 (18,2 m)
for sx in (-1, 1): pontas.append(("Centro", (cx + sx * 162.5, cz + 35.36), (sx, 0), 33.3, Z_ASF))
pontas.append(("Centro", (cx - 1.82, cz + 156.5), (0, 1), 18.2, Z_ASF)); pontas.append(("Centro", (cx - 1.82, cz - 158.3), (0, -1), 18.2, Z_ASF))
# 07/10 (Eduardo: "saídas indo pra lugar nenhum... pense como engenheiro de tráfego"): acessos secundários do anel do Centro
# perto de cada esquina, só entra/sai à direita (canteiro da avenida NÃO é cortado, sem semáforo). Saem da borda de fora do
# anel (sem vão de calçada). Leste +85,5/−114 e oeste −112: são as saídas que já existem no asfalto do Unity (medidas na ortofoto).
# "fixo" = em cima de saída que já existe no Unity; os outros podem deslizar até 25 m para ficar DE FRENTE para a rua do outro lado
ACESSOS_CENTRO = [((-162.5, 85.5), (-1, 0), "livre"), ((-162.5, -112.0), (-1, 0), "fixo"), ((162.5, 85.5), (1, 0), "fixo"), ((162.5, -114.0), (1, 0), "fixo"),
                  ((-93.34, 156.5), (0, 1), "livre"), ((98.28, 156.5), (0, 1), "livre"), ((-106.34, -158.3), (0, -1), "livre"), ((102.7, -158.3), (0, -1), "livre")]
for (lx, ly), d, modo in ACESSOS_CENTRO: pontas.append(("Centro", (cx + lx, cz + ly), d, 8.0, Z_ASF, modo))
INTERNAS_V = [{"ln": LineString(r_["pts"]), "larg": r_["larg"], "dupla": False, "nome": r_["nome"], "y0": r_["z"][0], "zs": r_["z"], "interna": True} for r_ in INT["ruas"]]
AVS = unary_union([v["ln"].buffer(L_AV / 2, cap_style="flat") for v in vias] + [c.buffer(r + 2.0) for c, r in rot])
INTERNAS = []; n_lig = 0; SEMAF = []
for q_ in pontas:
    n, p, d, larg, y = q_[:5]; riro = len(q_) > 5; modo = q_[5] if riro else ""
    if modo == "livre":                                          # alinha com a abertura de canteiro mais próxima do outro lado (≤ 25 m)
        melhor = None
        for w in vias:
            if "corte" not in w: continue
            c = w["corte"].centroid; vx, vz = c.x - p[0], c.y - p[1]; ao_longo = vx * d[0] + vz * d[1]; lado = (-d[1], d[0]); desvio = vx * lado[0] + vz * lado[1]
            if 0 < ao_longo < 90 and abs(desvio) < 25 and (melhor is None or abs(desvio) < abs(melhor)): melhor = desvio
        if melhor is not None: p = (p[0] + (-d[1]) * melhor, p[1] + d[0] * melhor); print(f"acesso do Centro alinhado {melhor:+.1f} m com a rua da frente")
    P = Point(p); raio = LineString([p, (p[0] + d[0] * 220, p[1] + d[1] * 220)])
    hit = raio.intersection(AVS)
    if hit.is_empty: INTERNAS.append((n, p, "não encontra avenida")); continue
    dist = min(raio.project(Point(g.coords[0])) for g in (hit.geoms if hasattr(hit, "geoms") else [hit]) if not g.is_empty)
    trecho = LineString([p, (p[0] + d[0] * dist, p[1] + d[1] * dist)])
    outros = unary_union([b for nm, b in zip(BN.keys(), bairros) if nm != n])
    proprio = box(*[BN[n][k] for k in (0, 2, 1, 3)])
    if trecho.intersection(outros).length > 0.5 or trecho.intersection(proprio).length > 60:
        INTERNAS.append((n, p, "atravessa quadra")); continue
    fim = (p[0] + d[0] * (dist + 2.0), p[1] + d[1] * (dist + 2.0))
    if riro:                                                     # de frente para ligação do outro lado (canteiro já aberto): vira cruzamento completo
        atravessa = LineString([p, (p[0] + d[0] * (dist + L_AV + 4), p[1] + d[1] * (dist + L_AV + 4))]).buffer(larg / 2)
        if any("corte" in w and w["corte"].intersection(atravessa).area > 0.5 * larg * L_AV for w in vias): riro = False
    lig = {"ln": LineString([p, fim]), "larg": larg, "dupla": False, "nome": f"Ligacao_{n}_{n_lig}", "y0": y, "riro": riro, "modo": modo, "p": p, "d": d, "dist": dist}
    if not riro:                                                 # principal: abre o canteiro e ganha semáforo
        lig["corte"] = LineString([p, (p[0] + d[0] * (dist + L_AV + 2), p[1] + d[1] * (dist + L_AV + 2))]).buffer(larg / 2 + 3.0, cap_style="flat")
        SEMAF.append([p[0] + d[0] * (dist - 4.0), p[1] + d[1] * (dist - 4.0)])
    vias.append(lig); n_lig += 1
# 07/10 (Eduardo: "preciso de saída para as rotatórias"): cada CANTO do anel do Centro vira uma perna da rotatória da esquina.
# Sai do quadrado do canto do anel (planta: anel 6,24 m, canto em ±159,64 / 153,66 e −155,48) em linha reta até dentro da
# pista de giro da rotatória mais próxima (para em r − 2 m do centro, antes da ilha).
_ccx, _ccz = 340.0 + (BN["Centro"][0] - BH["Centro"][0]), 343.5 + (BN["Centro"][2] - BH["Centro"][2])
for lx, ly in [(-161.8, 155.8), (161.8, 155.8), (-161.6, -157.6), (161.6, -157.6)]:   # ~1 m dentro da quina de fora do anel
    a_ = (_ccx + lx, _ccz + ly); c_, r_ = min(rot, key=lambda t: t[0].distance(Point(a_)))
    vx, vz = c_.x - a_[0], c_.y - a_[1]; L_ = math.hypot(vx, vz); fim = (a_[0] + vx / L_ * (L_ - (r_ - 2.0)), a_[1] + vz / L_ * (L_ - (r_ - 2.0)))
    vias.append({"ln": LineString([a_, fim]), "larg": 8.0, "dupla": False, "nome": f"Ligacao_Centro_canto_{len(vias)}", "y0": Z_ASF, "canto": True})
    print(f"canto do Centro {lx:+.0f},{ly:+.0f} -> rotatória ({c_.x:.0f},{c_.y:.0f}) r={r_}: {L_ - (r_ - 2.0):.1f} m")
vias += INTERNAS_V
print("ruas internas:", [v["nome"] for v in INTERNAS_V], "| prédios a tirar:", sorted(set(INT["tirar"]["Laje Nova"]) - {"M8", "ML1"}), INT["tirar"]["Centro"])
print("ligações:", n_lig, "| pontas internas (decisão do Eduardo):", [(n, [round(c, 1) for c in p], m) for n, p, m in INTERNAS])
R["semaforos"] = SEMAF
def poligonos(g):
    if g.is_empty: return []
    return list(g.geoms) if hasattr(g, "geoms") else [g]
# ---- vazios -> quadras novas (07/10, Eduardo: "preenche os vazios"): área da cidade dentro da perimetral − bairros −
#      corredores das vias − morro da Vila e lago. Cada vazio largo ganha ruas locais de 9 m (eixo no sentido do comprimento a
#      cada ~75 m + transversais a cada ~95 m), estendidas até tocar a via vizinha (viram cruzamento normal).
E = R["eixos"]
cidade = box(E["oeste"], E["sul"], E["leste"], E["norte"])
MORRO = box(-260.0, -320.0, 180.0, -112.0)                      # morro + lago: só AO SUL da Vila (07/10: medido no Unity, o resto é plano)
_vias_tmp = unary_union([v["ln"].buffer(v["larg"] / 2 + CALC, cap_style="flat") for v in vias] + [c.buffer(r + 2.0 + CALC) for c, r in rot])
vazios = cidade.difference(unary_union(bairros).buffer(1.0)).difference(_vias_tmp).difference(MORRO)
VAZIOS_TODOS = [g for g in poligonos(vazios) if g.area > 60]
vazios = [g for g in VAZIOS_TODOS if g.area > 1500]
LOCAIS = []
for vz in vazios:
    mrr = vz.minimum_rotated_rectangle; cs = list(mrr.exterior.coords)[:4]
    l1, l2 = math.dist(cs[0], cs[1]), math.dist(cs[1], cs[2])
    (a, b, c_) = (cs[0], cs[1], cs[2]) if l1 >= l2 else (cs[1], cs[2], cs[3])
    comp, larg_ = max(l1, l2), min(l1, l2)
    ux, uy = (b[0] - a[0]) / comp, (b[1] - a[1]) / comp; nx, ny = (c_[0] - b[0]) / larg_, (c_[1] - b[1]) / larg_
    ang = math.degrees(math.atan2(uy, ux)) % 90.0
    linhas = []
    if min(ang, 90.0 - ang) > 8.0 or larg_ < 60.0: continue          # vazio torto (borda curva) ou estreito: só lotes de frente para a via
    if larg_ > 70:                                                   # ruas no sentido do comprimento
        k = int(larg_ // 75)
        for i in range(1, k + 1):
            t = larg_ * i / (k + 1); p0 = (a[0] + nx * t - ux * 20, a[1] + ny * t - uy * 20)
            linhas.append(LineString([p0, (p0[0] + ux * (comp + 40), p0[1] + uy * (comp + 40))]))
    if comp > 120:                                                   # transversais
        k = int(comp // 95)
        for i in range(1, k + 1):
            t = comp * i / (k + 1); p0 = (a[0] + ux * t - nx * 20, a[1] + uy * t - ny * 20)
            linhas.append(LineString([p0, (p0[0] + nx * (larg_ + 40), p0[1] + ny * (larg_ + 40))]))
    for ln_ in linhas:
        g_ = ln_.intersection(vz.buffer(CALC + 5.0)).difference(unary_union(bairros).buffer(6.0))
        for seg in (g_.geoms if hasattr(g_, "geoms") else [g_]):
            if seg.geom_type == "LineString" and seg.length > 25: LOCAIS.append(seg)
# toda rua local termina em outra rua (avenida, ligação ou outra local): ponta que não toca rua é recuada até o último
# cruzamento; se não cruza nada, a rua sai (nada de rua morrendo em muro ou em bairro)
_rede = unary_union([v["ln"].buffer(v["larg"] / 2 + 0.5, cap_style="flat") for v in vias if not v.get("interna")] + [c.buffer(r + 2.5) for c, r in rot])
for _ in range(3):
    novos = []
    for i, l_ in enumerate(LOCAIS):
        outros = unary_union([_rede] + [o.buffer(L_RUA / 2) for j, o in enumerate(LOCAIS) if j != i])
        cortes = sorted(l_.project(Point(c)) for g in [l_.intersection(outros.boundary)] for c in (
            [g] if g.geom_type == "Point" else [q for q in getattr(g, "geoms", []) if q.geom_type == "Point"]))
        a0 = 0.0 if outros.contains(Point(l_.coords[0])) or outros.distance(Point(l_.coords[0])) < 0.5 else (cortes[0] if cortes else None)
        a1 = l_.length if outros.contains(Point(l_.coords[-1])) or outros.distance(Point(l_.coords[-1])) < 0.5 else (cortes[-1] if cortes else None)
        if a0 is None or a1 is None or a1 - a0 < 25: continue
        from shapely.ops import substring
        novos.append(substring(l_, a0, a1))
    LOCAIS = novos
vias += [{"ln": l_, "larg": L_RUA, "dupla": False, "nome": f"Rua_local_{i}", "y0": Z_ASF, "local": True} for i, l_ in enumerate(LOCAIS)]
# acesso "livre" do Centro com rua local chegando do outro lado da avenida (≤ 25 m de desencontro): alinha os dois eixos e vira
# cruzamento completo (canteiro aberto + semáforo) — nada de cruzamento em degrau
for lig in [w for w in vias if w.get("modo") == "livre"]:
    p, d, dist = lig["p"], lig["d"], lig["dist"]; lado = (-d[1], d[0]); melhor = None
    for l_ in LOCAIS:
        for e in (l_.coords[0], l_.coords[-1]):
            vx, vz = e[0] - p[0], e[1] - p[1]; ao_longo = vx * d[0] + vz * d[1]; desvio = vx * lado[0] + vz * lado[1]
            if dist < ao_longo < dist + L_AV + 15 and abs(desvio) < 25 and (melhor is None or abs(desvio) < abs(melhor)): melhor = desvio
    if melhor is None: continue
    p = (p[0] + lado[0] * melhor, p[1] + lado[1] * melhor)
    lig["ln"] = LineString([p, (p[0] + d[0] * (dist + 2.0), p[1] + d[1] * (dist + 2.0))]); lig["riro"] = False
    lig["corte"] = LineString([p, (p[0] + d[0] * (dist + L_AV + 2), p[1] + d[1] * (dist + L_AV + 2))]).buffer(lig["larg"] / 2 + 3.0, cap_style="flat")
    SEMAF.append([p[0] + d[0] * (dist - 4.0), p[1] + d[1] * (dist - 4.0)])
    print(f"acesso do Centro {lig['nome']} alinhado {melhor:+.1f} m com a rua local da frente -> cruzamento completo")
print("vazios:", len(vazios), "(%.1f ha)" % (sum(v.area for v in vazios) / 1e4), "| ruas locais novas:", len(LOCAIS), "(%.0f m)" % sum(l.length for l in LOCAIS))
# ---- asfalto
VIAS_CHAO = [v for v in vias if not v.get("interna")]
pecas = [v["ln"].buffer(v["larg"] / 2, cap_style="flat", join_style="round") for v in VIAS_CHAO]
pecas += [c.buffer(r + 2.0) for c, r in rot]                                     # anel da rotatória (pista 11 m)
asf = unary_union(pecas)
asf = asf.buffer(GUIA, join_style="round").buffer(-GUIA, join_style="round")      # quinas internas arredondadas (guia)
ilhas = unary_union([c.buffer(r - 9.0) for c, r in rot])
asf = asf.difference(ilhas)
# ---- calçada (nunca dentro do asfalto, nem dentro dos bairros: eles têm as suas)
bairros_u = unary_union(bairros)
faixa = asf.union(ilhas).buffer(CALC, join_style="round")
# fecha qualquer vão de até 16 m entre a calçada e o bairro (fechamento morfológico): sem tira de grama sobrando
faixa = faixa.union(faixa.union(bairros_u).buffer(8.0, join_style="mitre").buffer(-8.0, join_style="mitre").difference(bairros_u)
                    .intersection(faixa.buffer(16.0)))
calc = faixa.difference(asf).difference(ilhas).difference(bairros_u)
asf_int = unary_union([v["ln"].buffer(v["larg"] / 2, cap_style="flat") for v in vias if v.get("interna")])
# calçada só nas LATERAIS (tampas retas): nas pontas a rua interna entra direto na rua do bairro, sem guia atravessada
pontas_int = unary_union([Point(c).buffer(v["larg"] / 2 + 3.5) for v in vias if v.get("interna") for c in (v["ln"].coords[0], v["ln"].coords[-1])])
calc_int = unary_union([v["ln"].buffer(v["larg"] / 2 + 1.5, cap_style="flat") for v in vias if v.get("interna")]).difference(asf_int).difference(pontas_int)
# guia só ao lado das quadras: corta exatamente nas ruas que já existem no Centro (planta_centro.json, retângulos das ruas)
_PC = json.load(open(os.path.join(PASTA, "..", "centro", "planta_centro.json"), encoding="utf-8")); _ccx, _ccz = centro_novo("Centro")
ruas_centro = unary_union([box(r_["x0"] + _ccx, r_["y0"] + _ccz, r_["x1"] + _ccx, r_["y1"] + _ccz) for r_ in _PC["ruas"]])
calc_int = unary_union([g for g in poligonos(calc_int.difference(ruas_centro.buffer(0.3, join_style="mitre"))) if g.area > 2.0])          # calçada de 1,5 m nas ruas internas (só guia)        # até encostar na borda do bairro: sem vão de grama
# ---- canteiros centrais (só avenidas), abertos nos cruzamentos
cant = []
for i, v in enumerate(VIAS_CHAO):
    if not v["dupla"]: continue
    outras = unary_union([pecas[j] for j in range(len(VIAS_CHAO)) if j != i] + [c.buffer(r + 2.0) for c, r in rot])
    cortes = unary_union([w["corte"] for w in vias if "corte" in w])              # abertura do canteiro em cada ligação
    m = v["ln"].buffer(L_CANT / 2, cap_style="flat").difference(outras.buffer(5.0)).difference(cortes)
    if not m.is_empty: cant.append(m)
cant = unary_union(cant).intersection(asf) if cant else Polygon()
asf_pista = asf.difference(cant)
# ---- marcas: faixas de pedestre na boca de cada cruzamento + tracejado
juncao = unary_union([pecas[j].intersection(pecas[k]) for j in range(len(VIAS_CHAO)) for k in range(j + 1, len(VIAS_CHAO))
                      if pecas[j].intersects(pecas[k])] + [c.buffer(r + 2.0) for c, r in rot])
zebras = []
discos = unary_union([c.buffer(r + 2.0) for c, r in rot])
for i, v in enumerate(VIAS_CHAO):
    ln = v["ln"]
    # uma faixa por boca: ruas = na boca do cruzamento com a avenida; avenidas = antes de cada rotatória e uma antes de cada
    # ligação (do lado de quem chega), sempre FORA da área do cruzamento
    for comp in (juncao.geoms if hasattr(juncao, "geoms") else [juncao]):
        e_rot = comp.intersects(discos)
        inter = ln.intersection(comp.buffer(0.5))
        for seg in (inter.geoms if hasattr(inter, "geoms") else [inter]):
            if seg.is_empty or seg.length < 1: continue
            a0, a1 = sorted((ln.project(Point(seg.coords[0])), ln.project(Point(seg.coords[-1]))))
            if v["dupla"] and not e_rot: cand = [a0 - 3.5]                         # avenida x ligação: só uma, antes
            else: cand = [a0 - 3.5, a1 + 3.5]
            for d in cand:
                if d < 1 or d > ln.length - 1: continue
                p = ln.interpolate(d)
                if juncao.buffer(0.5).contains(p) or not asf_pista.buffer(0.1).contains(p): continue
                a, b = ln.interpolate(max(0, d - 0.5)), ln.interpolate(min(ln.length, d + 0.5))
                ux, uy = b.x - a.x, b.y - a.y; L = math.hypot(ux, uy) or 1; ux, uy = ux / L, uy / L; nx, ny = -uy, ux
                meia = v["larg"] / 2 - 0.4
                k = -meia
                while k < meia - 0.4:                                            # listras de 0,5 m a cada 1 m, 3 m de comprimento
                    cx, cy = p.x + nx * (k + 0.25), p.y + ny * (k + 0.25)
                    zebras.append(Polygon([(cx - ux * 1.5 - nx * 0.25, cy - uy * 1.5 - ny * 0.25), (cx + ux * 1.5 - nx * 0.25, cy + uy * 1.5 - ny * 0.25),
                                           (cx + ux * 1.5 + nx * 0.25, cy + uy * 1.5 + ny * 0.25), (cx - ux * 1.5 + nx * 0.25, cy - uy * 1.5 + ny * 0.25)]))
                    k += 1.0
zebras = unary_union(zebras).intersection(asf_pista) if zebras else Polygon()
traco = []
zona_sem = juncao.buffer(8.0)
for v in VIAS_CHAO:
    ln = v["ln"]; offs = (-5.5, -2.0, 2.0, 5.5) if v["dupla"] else (0.0,)
    for off in offs:
        if v["dupla"] and abs(off) == 2.0: continue                                # a guia do canteiro faz a separação
        lo = ln.offset_curve(off) if off else ln
        if lo.is_empty: continue
        s = 2.0
        while s < lo.length - 2:
            seg = LineString([lo.interpolate(s), lo.interpolate(min(lo.length, s + 3.0))])
            if not seg.intersects(zona_sem): traco.append(seg.buffer(0.08 if v["dupla"] else 0.075, cap_style="flat"))
            s += 9.0 if v["dupla"] else 7.0
amarelo = unary_union([t for t, v in zip(traco, [None] * len(traco))]) if False else None
branco = unary_union(traco) if traco else Polygon()

# ---- malhas (earcut) com guia (parede) nas peças elevadas
RAMPAS = [(v["ln"], v["y0"], v["larg"]) for v in vias if v["y0"] > Z_ASF + 0.05 and not v.get("interna")]
INT_Z = [(v["ln"], v["zs"], v["larg"]) for v in vias if v.get("interna")]
def z_linha(ln, zs, d):
    cs = list(ln.coords); acc = 0.0
    for i in range(len(cs) - 1):
        L = math.dist(cs[i], cs[i + 1])
        if acc + L >= d or i == len(cs) - 2: t = min(1.0, max(0.0, (d - acc) / L)); return zs[i] + (zs[i + 1] - zs[i]) * t
        acc += L
    return zs[-1]
MODO_INT = [False]
def altura(x, y, z):
    """malhas internas: cota do traçado da rua interna; chão: plano, exceto ligações que saem de rua mais alta (rampa)"""
    pt = Point(x, y)
    if MODO_INT[0]:
        ln, zs, larg = min(INT_Z, key=lambda t: t[0].distance(pt)); return z - Z_ASF + z_linha(ln, zs, ln.project(pt))
    for ln, y0, larg in RAMPAS:
        pt = Point(x, y)
        if ln.distance(pt) <= larg / 2 + CALC + 16.5:
            t = ln.project(pt) / ln.length; return z + (y0 - Z_ASF) * (1.0 - t)
    return z
def malha(g, z, parede=False, z_base=0.0, guia=None):
    V, T = [], []
    g = g.segmentize(2.0) if not g.is_empty else g
    for p in poligonos(g):
        if p.geom_type != "Polygon" or p.area < 0.05: continue
        aneis = [np.array(p.exterior.coords[:-1])] + [np.array(h.coords[:-1]) for h in p.interiors]
        pts = np.vstack(aneis); fins = np.cumsum([len(a) for a in aneis]).astype(np.uint32)
        tri = earcut.triangulate_float64(pts, fins).reshape(-1, 3)
        b = len(V); V += [(float(x), float(y), altura(x, y, z)) for x, y in pts]; T += [tuple(int(b + t) for t in tr) for tr in tri]
        if parede:
            for a in aneis:
                n = len(a)
                for i in range(n):
                    p0, p1 = a[i], a[(i + 1) % n]; b = len(V)
                    z0_, z1_ = altura(p0[0], p0[1], z), altura(p1[0], p1[1], z)
                    b0_, b1_ = (z0_ - guia, z1_ - guia) if guia else (z_base, z_base)
                    V += [(float(p0[0]), float(p0[1]), z0_), (float(p1[0]), float(p1[1]), z1_), (float(p1[0]), float(p1[1]), b1_), (float(p0[0]), float(p0[1]), b0_)]
                    T += [(b, b + 2, b + 1), (b, b + 3, b + 2)]
    return {"v": V, "t": T}
# ---- quadras: lote (piso) e prédios virados para a rua, ao longo da borda de cada quadra
import random as _rnd; _rnd.seed(11)
quadras = unary_union(vazios).difference(asf.union(calc).buffer(0.3)) if vazios else Polygon()
lotes = [q for q in poligonos(quadras) if q.area > 300]
predios = []; ocup = []
for q in lotes:
    anel = q.buffer(-0.5).exterior if not q.buffer(-0.5).is_empty and q.buffer(-0.5).geom_type == "Polygon" else None
    if anel is None: continue
    s_ = 0.0; L_ = anel.length
    while s_ < L_ - 9:
        w = _rnd.choice((8.0, 9.0, 10.0, 12.0)); p0 = anel.interpolate(s_); p1 = anel.interpolate(min(L_, s_ + w))
        ux, uy = p1.x - p0.x, p1.y - p0.y; Lw = math.hypot(ux, uy) or 1; ux, uy = ux / Lw, uy / Lw
        nx, ny = -uy, ux                                             # para dentro (anel anti-horário do shapely)
        if not q.contains(Point(p0.x + nx * 3 + ux * w / 2, p0.y + ny * 3 + uy * w / 2)): nx, ny = uy, -ux
        prof = _rnd.choice((10.0, 12.0, 14.0))
        pol = Polygon([(p0.x, p0.y), (p0.x + ux * w, p0.y + uy * w), (p0.x + ux * w + nx * prof, p0.y + uy * w + ny * prof), (p0.x + nx * prof, p0.y + ny * prof)]).buffer(-0.4, join_style="mitre")
        if not pol.is_empty and q.contains(pol) and not any(pol.intersects(o) for o in ocup[-40:]):
            ocup.append(pol); predios.append((pol, _rnd.choice((2, 2, 3, 3, 4)), _rnd.randrange(8)))
        s_ += w + _rnd.choice((0.0, 0.0, 2.0))
# o que sobrou sem prédio (vazio pequeno, canto, sobra de lote) vira praça: piso de calçada + árvores a cada ~12 m
com_predio = unary_union([p for p, _, _ in predios]) if predios else Polygon()
pracas = unary_union([q for q in lotes if not q.intersects(com_predio)] + [g.difference(asf.union(calc).buffer(0.3)) for g in VAZIOS_TODOS if g.area <= 1500])
pracas = unary_union([g for g in poligonos(pracas) if g.area > 40])
lotes = [q for q in lotes if q.intersects(com_predio)]; quadras = unary_union(lotes) if lotes else Polygon()
# grandes (> 3000 m²) = PARQUE: gramado + bosques + trilha de calçada a 4 m da borda; pequenos = praça pavimentada
parques = unary_union([g for g in poligonos(pracas) if g.area > 3000]); pracas = unary_union([g for g in poligonos(pracas) if g.area <= 3000])
trilhas = unary_union([g.buffer(-4.0).exterior.buffer(1.25) for g in poligonos(parques) if not g.buffer(-4.0).is_empty and g.buffer(-4.0).geom_type == "Polygon"]) if not parques.is_empty else Polygon()
trilhas = trilhas.intersection(parques)
arv_parque = []
for g in poligonos(parques):
    x0, y0, x1, y1 = g.bounds; yy = y0 + 8
    while yy < y1 - 6:
        xx = x0 + 8
        while xx < x1 - 6:
            px_, py_ = xx + _rnd.uniform(-3, 3), yy + _rnd.uniform(-3, 3)
            ruido_ = math.sin(px_ / 23.0) * math.cos(py_ / 17.0) + 0.4 * math.sin((px_ + py_) / 11.0)
            if ruido_ > 0.15 and g.buffer(-7.0).contains(Point(px_, py_)): arv_parque.append([round(px_, 2), round(py_, 2)])
            xx += 9
        yy += 9
arv_praca = []
for g in poligonos(pracas):
    x0, y0, x1, y1 = g.bounds; yy = y0 + 6
    while yy < y1 - 3:
        xx = x0 + 6
        while xx < x1 - 3:
            if g.buffer(-3.0).contains(Point(xx, yy)): arv_praca.append([round(xx, 2), round(yy, 2)])
            xx += 12
        yy += 12
print("quadras novas:", len(lotes), "| prédios:", len(predios), "| praças:", len(poligonos(pracas)), "(%.0f m²)" % pracas.area, "| árvores nas praças:", len(arv_praca))
def caixas(lista):
    V, T = [], []
    for pol, and_, cor in lista:
        cs = list(pol.exterior.coords)[:-1]; h = and_ * 3.0; b = len(V)
        V += [(x, y, Z_CALC) for x, y in cs] + [(x, y, Z_CALC + h) for x, y in cs]; n = len(cs)
        T += [(b + n, b + n + 1, b + n + 2), (b + n, b + n + 2, b + n + 3)]
        for i in range(n): j = (i + 1) % n; T += [(b + i, b + j, b + n + j), (b + i, b + n + j, b + n + i)]
    return {"v": V, "t": T}
saida = {
    "Asfalto_avenidas": dict(malha(asf_pista, Z_ASF), mat="asfalto"),
    "Calcadas_avenidas": dict(malha(calc, Z_CALC, parede=True, z_base=-0.05), mat="calcada"),
    "Calcadas_ruas_internas": None, "Asfalto_ruas_internas": None,
    "Quadras_novas_lotes": dict(malha(quadras, Z_CALC - 0.02), mat="lote"),
    "Pracas_novas": dict(malha(pracas, Z_CALC - 0.01), mat="calcada"),
    "Parques_novos": dict(malha(parques.difference(trilhas), Z_CALC - 0.03), mat="grama_canteiro"),
    "Parques_trilhas": dict(malha(trilhas, Z_CALC - 0.01), mat="calcada"),
    "Predios_novos": dict(caixas(predios), mat="predio"),
    "Canteiros_centrais": dict(malha(cant, Z_CALC, parede=True, z_base=Z_ASF), mat="grama_canteiro"),
    "Ilhas_rotatorias": dict(malha(ilhas, Z_CALC, parede=True, z_base=Z_ASF), mat="grama_canteiro"),
    "Faixas_pedestre": dict(malha(zebras, Z_MARCA), mat="tinta_branca"),
    "Faixas_tracejadas": dict(malha(branco, Z_MARCA), mat="tinta_branca"),
}
MODO_INT[0] = True
saida["Asfalto_ruas_internas"] = dict(malha(asf_int, Z_ASF), mat="asfalto_bairro")
saida["Calcadas_ruas_internas"] = dict(malha(calc_int, Z_CALC, parede=True, guia=0.2), mat="calcada")
MODO_INT[0] = False
# árvores nos canteiros (a cada 14 m, longe das pontas) e nas ilhas
arv = []
for c in poligonos(cant):
    ln = LineString(c.minimum_rotated_rectangle.exterior.coords) if False else None
for v in vias:
    if not v["dupla"]: continue
    s = 7.0
    while s < v["ln"].length - 7:
        p = v["ln"].interpolate(s)
        if cant.buffer(-0.5).contains(p): arv.append([round(p.x, 2), round(p.y, 2)])
        s += 14.0
arv += [[round(c.x, 2), round(c.y, 2)] for c, r in rot] + arv_praca + arv_parque
print("parques:", len(poligonos(parques)), "(%.1f ha)" % (parques.area / 1e4), "árvores nos parques:", len(arv_parque), "| praças pavimentadas: %.0f m²" % pracas.area)
saida["_arvores"] = arv
T_ = os.path.join(PASTA, "..", "trafego"); G_ = json.load(open(os.path.join(T_, "asfalto.json"))); NX_, NZ_, X0_, Z0_ = G_["nx"], G_["nz"], G_["x0"], G_["z0"]
RAW_ = np.fromfile(os.path.join(T_, "asfalto.bin"), dtype=np.uint8, count=NX_ * NZ_).reshape(NZ_, NX_).astype(bool)
ALT_ = np.fromfile(os.path.join(T_, "asfalto.bin"), dtype=np.float32, offset=NX_ * NZ_).reshape(NZ_, NX_)
ref = []
for n_, h_ in R["bairros_hoje"].items():
    v_ = BN[n_]; dx_, dz_ = v_[0] - h_[0], v_[2] - h_[2]
    i0_, i1_, j0_, j1_ = int(h_[0] - X0_), int(h_[1] - X0_), int(h_[2] - Z0_), int(h_[3] - Z0_)
    for j in range(j0_, j1_):
        row = RAW_[j, i0_:i1_]; i = 0
        while i < len(row):
            if not row[i]: i += 1; continue
            k = i; zc = round(float(ALT_[j, i0_ + i]), 1)
            while k < len(row) and row[k] and abs(float(ALT_[j, i0_ + k]) - zc) < 0.5: k += 1
            ref.append([X0_ + i0_ + i + dx_, X0_ + i0_ + k + dx_, Z0_ + j + dz_, zc]); i = k
saida["_ref_ruas"] = ref
saida["_internas"] = [[n, list(p), m] for n, p, m in INTERNAS]; saida["_ligacoes"] = [[list(v["ln"].coords), v["larg"], v["y0"]] for v in vias if not v["dupla"]]
saida["_bairros_novos"] = R["bairros_novos"]; saida["_bairros_hoje"] = R["bairros_hoje"]; saida["_semaforos"] = R["semaforos"]
# conferência: calçada dentro de asfalto/cruzamento?
inv = calc.intersection(asf).area + calc.intersection(juncao).area
print("asfalto %.0f m², calçada %.0f m², canteiro %.0f m², ilhas %.0f m², faixas de pedestre %.0f m², árvores %d"
      % (asf_pista.area, calc.area, cant.area, ilhas.area, zebras.area, len(arv)))
print("calçada dentro de asfalto ou cruzamento: %.3f m²" % inv)
for k, m in saida.items():
    if not k.startswith("_"): print(" ", k, len(m["v"]), "vértices", len(m["t"]), "triângulos")
json.dump(saida, open(os.path.join(PASTA, "malha.json"), "w"))
