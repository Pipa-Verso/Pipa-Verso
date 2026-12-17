# Casas novas (16/10/2026): planeja a troca das 454 casas genéricas das quadras novas
# (tools/malha/unity/malha_viaria.json "_casas") pelos modelos de cenarios/Casas em ESCALA REAL,
# juntando lotes vizinhos ao longo de cada rua até a casa caber (pedido do Eduardo).
# Lotes perto da Praça/Parque usam os modelos "Praça do vento"; os outros, "Vila Relo e Laje Nova".
# Saída: plano_quadras.json (coordenadas do Blender da malha viária: X = x Unity (leste), Y = z Unity (norte)).
# Uso: python -I planejar_quadras.py
import json, math, os, random
from shapely.geometry import Polygon, Point
from shapely.ops import unary_union
from shapely import affinity

AQUI = os.path.dirname(os.path.abspath(__file__))
LOTES = os.path.join(AQUI, "..", "malha", "unity", "malha_viaria.json")
CATALOGO = os.path.join(AQUI, "catalogo_real.json")   # tamanhos em escala real (gerado no Blender)
import sys
FONTE = sys.argv[1] if len(sys.argv) > 1 else "quadras"   # "quadras" (454 lotes) ou "bairros" (Praça do Vento + Laje Nova)
# "praca_cheia" (17/10, Eduardo: "coloque casas em todos esses lotes verdes"): mantém as casas Vila/Laje aprovadas das
# quadras e refaz só o lado da Praça, juntando lotes de frente e de trás e usando o terreno livre do quarteirão.
PRACA_CHEIA = len(sys.argv) > 2 and sys.argv[2] == "praca_cheia"
SAIDA = os.path.join(AQUI, ("plano_quadras_praca_cheia.json" if PRACA_CHEIA else "plano_quadras.json") if FONTE == "quadras" else "plano_bairros.json")
BAIRROS_JSON = os.path.join(AQUI, "bairros_predios.json")
# Laje Nova: ficam os prédios do circuito de telhados (B1–B6, pontes/passarela) e as lojas com nome
MANTER_LAJE = {"Predio_B1", "Predio_B2", "Predio_B3", "Predio_B4", "Predio_B5", "Predio_B6",
               "Predio_Loja_Materiais", "Predio_Venda_Refrescos", "Predio_Quiosque_Praca"}
rnd = random.Random(1610)

# bairros (limites no Unity depois da malha viária: x0, x1, z0, z1)
BAIRROS = {"Vila": (-95, 90, -110, 74), "Laje": (-180, 160, 208, 439), "Praca": (582, 960, -88, 168)}
GRUPO = {"Vila": "VL", "Laje": "VL", "Praca": "PR"}
# frente de cada modelo no espaço local do Blender (lado da porta/portão)
FRENTE = {"Vila_Casa1": (0, 1), "Vila_Casa2": (0, 1), "Vila_Casa3": (1, 0), "Galpao": (1, 0), "Loterica": (1, 0),
          "Mecanica": (0, -1), "Predio1": (0, -1), "Praca_Casa1": (0, -1), "Praca_Casa2": (-1, 0)}
# fachadas alternativas que também têm porta (Casa1 da Praça: porta lateral em −X, 16,7 m de frente × 13,1 de fundo)
FRENTE_ALT = {"Praca_Casa1": [(-1, 0)]}
COMUNS = {"VL": [("Vila_Casa3", 0.30), ("Vila_Casa1", 0.40), ("Vila_Casa2", 0.30)], "PR": [("Praca_Casa1", 1.0)]}
ESPECIAIS = {"VL": ["Predio1", "Galpao", "Mecanica", "Loterica"], "PR": ["Praca_Casa2", "Praca_Casa2", "Praca_Casa2"]}
if FONTE == "bairros": ESPECIAIS = {"VL": ["Predio1"], "PR": ["Praca_Casa2"]}
N_CORES = 6
TOL = 0.1           # folga de encaixe dentro dos lotes (m)
JUNTA = {"VL": 0.5, "PR": 1.5}  # fecha vãos entre lotes: Vila/Laje só o vão de 0,8 m; Praça também o vão de fundo (até 3 m)
VAO = {"VL": (0.0, 0.4), "PR": (0.8, 2.0)}   # vão lateral entre casas: vila colada, Praça com recuo
RECUO = {"VL": (0.0, 0.3), "PR": (0.0, 0.1)} # recuo da fachada em relação à frente do lote


def dist_bairro(x, z, b):
    x0, x1, z0, z1 = b
    return math.hypot(max(x0 - x, 0, x - x1), max(z0 - z, 0, z - z1))


def terreno_livre_praca(casas, caixa=(570, 975, -110, 175), tirar_lotes=True):
    import struct
    import numpy as np
    from shapely.geometry import box
    MV = json.load(open(LOTES, encoding="utf-8")); BIN = LOTES[:-5] + ".bin"
    x0, x1, y0, y1 = caixa
    tris = []
    with open(BIN, "rb") as fh:
        for nome in ("Asfalto", "Calcadas", "Canteiros_centrais"):
            i = MV["malhas"].get(nome)
            if not i: continue
            fh.seek(i["pos"]); nv, nt, npar = struct.unpack("<iii", fh.read(12))
            U = np.frombuffer(fh.read(nv * 12), np.float32).reshape(-1, 3, 3)[:nt]
            for t in U:
                if x0 - 5 < t[0, 0] < x1 + 5 and y0 - 5 < t[0, 2] < y1 + 5:
                    pg = Polygon([(v[0], v[2]) for v in t])
                    if pg.area > 1e-4: tris.append(pg)
    rua = unary_union(tris).buffer(0.3)
    quad = unary_union([Polygon([(l[0] + l[2] * a * l[5] / 2 - l[3] * b * l[4] / 2, l[1] + l[3] * a * l[5] / 2 + l[2] * b * l[4] / 2)
                                 for a, b in ((1, 1), (1, -1), (-1, -1), (-1, 1))]) for l in MV["_casas"]]).buffer(0.8)
    livre = box(x0, y0, x1, y1).difference(rua)
    if tirar_lotes: livre = livre.difference(quad)
    partes = list(getattr(livre, "geoms", [livre]))
    cs = unary_union(casas).buffer(1.0)
    return unary_union([q for q in partes if q.intersects(cs)])


def main():
    cat = json.load(open(CATALOGO, encoding="utf-8"))
    if FONTE == "quadras":
        lotes = [list(l) + [0.0, None, "lote_%03d" % i] for i, l in enumerate(json.load(open(LOTES, encoding="utf-8"))["_casas"])]
    else:   # cada casa/prédio genérico do bairro vira um "lote" (planta, frente, cota da base)
        lotes = []
        for p in json.load(open(BAIRROS_JSON, encoding="utf-8")):
            if p["manter"] or p["nome"] in MANTER_LAJE: continue
            fx, fz = p["f"]; dx, dz = p["x1"] - p["x0"], p["y1"] - p["y0"]
            w, d = (dx, dz) if fx == 0 else (dz, dx)
            lotes.append([(p["x0"] + p["x1"]) / 2, (p["y0"] + p["y1"]) / 2, fx, fz, w, d, p["z"], "PR" if p["bairro"] == "Praca" else "VL", p["nome"]])
    L = []
    for i, (x, z, fx, fz, w, d, zb, gfix, nome) in enumerate(lotes):
        bx, by = x, z                        # Blender (mesmo sistema do Malha_Viaria.blend)
        f = (fx, fz); n = math.hypot(*f); f = (f[0] / n, f[1] / n)
        t = (-f[1], f[0])                    # eixo da rua (largura do lote)
        cs = [(bx + f[0] * a * d / 2 + t[0] * b * w / 2, by + f[1] * a * d / 2 + t[1] * b * w / 2) for a, b in ((1, 1), (1, -1), (-1, -1), (-1, 1))]
        g = gfix or GRUPO[min(BAIRROS, key=lambda k: dist_bairro(x, z, BAIRROS[k]))]
        if FONTE == "bairros": g = f"{g}@{round(zb)}"      # cada patamar da Laje Nova é um terreno separado
        L.append(dict(i=i, c=(bx, by), f=f, t=t, w=w, d=d, poly=Polygon(cs), g=g, z=zb, nome=nome))
    plano, ocupado = [], []

    # fileiras: mesma frente e mesma linha de fachada, ordenadas ao longo da rua
    fileiras = {}
    for l in L:
        ang = round(math.degrees(math.atan2(l["f"][1], l["f"][0])) / 5) * 5
        linha = l["c"][0] * l["f"][0] + l["c"][1] * l["f"][1] + l["d"] / 2
        chave = (l["g"], ang, round(linha / 1.5))
        fileiras.setdefault(chave, []).append(l)
    for k in fileiras:
        fileiras[k].sort(key=lambda l: l["c"][0] * l["t"][0] + l["c"][1] * l["t"][1])

    G = sorted({l["g"] for l in L}); B = lambda g: g.split("@")[0]
    uniao = {g: unary_union([l["poly"].buffer(JUNTA[B(g)], join_style=2) for l in L if l["g"] == g]).buffer(-JUNTA[B(g)], join_style=2).buffer(TOL) for g in G}

    # especiais grandes podem juntar também pelo vão de fundo (até 3 m)
    uniao_esp = {g: unary_union([l["poly"].buffer(1.5, join_style=2) for l in L if l["g"] == g]).buffer(-1.5, join_style=2).buffer(TOL) for g in G}

    if FONTE == "bairros":
        # Praça do Vento: as casas podem usar o gramado livre atrás delas, dentro do mesmo quarteirão
        # (fora de asfalto/calçada, fora dos lotes das quadras já aprovados, sem a praça central)
        livre = terreno_livre_praca([l["poly"] for l in L if B(l["g"]) == "PR"])
        for g in G:
            if B(g) == "PR":
                uniao[g] = uniao[g].union(livre); uniao_esp[g] = uniao_esp[g].union(livre)

    vl_aprovadas = []
    if FONTE == "quadras" and PRACA_CHEIA:
        from shapely.geometry import box as _box
        vl_aprovadas = [c for c in json.load(open(os.path.join(AQUI, "plano_quadras_APROVADO_2026-10-16.json"), encoding="utf-8"))["casas"] if c["grupo"] == "VL"]
        lpr = [l for l in L if B(l["g"]) == "PR"]
        xs = [p for l in lpr for p in (l["poly"].bounds[0], l["poly"].bounds[2])]; ys = [p for l in lpr for p in (l["poly"].bounds[1], l["poly"].bounds[3])]
        livre = terreno_livre_praca([l["poly"] for l in lpr], (min(xs) - 25, max(xs) + 25, min(ys) - 25, max(ys) + 25), tirar_lotes=False)
        for nb, (bx0, bx1, bz0, bz1) in {"Praca": (582, 960, -88, 168), "Parque": (582, 974, 208, 500), "Centro": (203, 539, 208, 534), "Arena": (199, 542, -105, 168)}.items():
            livre = livre.difference(_box(bx0, bz0, bx1, bz1))
        uniao["PR"] = uniao["PR"].union(livre); uniao_esp["PR"] = uniao_esp["PR"].union(livre)
    praca_aprovada = []
    if FONTE == "bairros":
        # Laje Nova: nada em cima de escadas, pontes, rampa, praça e pátio (folga de 1,5 m para chegar/sair)
        ob = json.load(open(os.path.join(AQUI, "obstaculos_laje.json"), encoding="utf-8"))
        def u_(filtro, folga):
            return unary_union([Polygon(t) for n, ts in ob.items() if filtro(n) for t in ts if Polygon(t).area > 1e-4]).buffer(folga)
        esc = lambda n: n.startswith(("Escada", "Ponte", "Passarela"))
        bloq = u_(esc, 3.0).union(u_(lambda n: not esc(n), 1.5))   # escadas/pontes: 3 m para chegar e sair
        for g in G:
            if B(g) == "VL":
                uniao[g] = uniao[g].difference(bloq); uniao_esp[g] = uniao_esp[g].difference(bloq)
        # Praça do Vento já APROVADA (16/10): entra igual, do plano aprovado
        praca_aprovada = [c for c in json.load(open(os.path.join(AQUI, "plano_bairros_praca_APROVADA_2026-10-16.json"), encoding="utf-8"))["casas"]
                          if c["grupo"].startswith("PR")]

    def pegada(modelo, centro, yaw):
        lx, ly = cat[modelo]["tam"][0], cat[modelo]["tam"][1]
        p = Polygon([(-lx / 2, -ly / 2), (lx / 2, -ly / 2), (lx / 2, ly / 2), (-lx / 2, ly / 2)])
        p = affinity.rotate(p, yaw, origin=(0, 0)); return affinity.translate(p, *centro)

    def tenta(modelo, fil_lotes, s, recuo, g):
        ordem = [FRENTE[modelo]] + FRENTE_ALT.get(modelo, [])
        if PRACA_CHEIA: ordem = ordem[::-1]
        for fl in ordem:
            r = tenta_frente(modelo, fil_lotes, s, recuo, g, fl)
            if r: return r
        return None

    def tenta_frente(modelo, fil_lotes, s, recuo, g, fl):
        """casa com a fachada na linha da fileira, começando em s ao longo da rua; devolve (centro, yaw, pegada) ou None"""
        l0 = fil_lotes[0]; f, t = l0["f"], l0["t"]
        yaw = math.degrees(math.atan2(f[1], f[0]) - math.atan2(fl[1], fl[0]))
        lx, ly = cat[modelo]["tam"][0], cat[modelo]["tam"][1]
        largura = lx if fl[0] == 0 else ly      # medida ao longo da rua
        fundo = ly if fl[0] == 0 else lx
        linha = l0["c"][0] * f[0] + l0["c"][1] * f[1] + l0["d"] / 2
        u = s + largura / 2
        cx = f[0] * (linha - recuo - fundo / 2) + t[0] * u
        cy = f[1] * (linha - recuo - fundo / 2) + t[1] * u
        pg = pegada(modelo, (cx, cy), yaw)
        if not (uniao_esp if modelo in ESPECIAIS[B(g)] else uniao)[g].contains(pg): return None
        if any(pg.intersects(o) and pg.intersection(o).area > 0.05 for o in ocupado): return None
        return (cx, cy), yaw, pg, largura

    def lotes_de(pg):
        return [l["i"] for l in L if l["poly"].intersection(pg).area > 0.25 * l["poly"].area]

    def por(modelo, cen, yaw, pg, g):
        ocupado.append(pg); lts = lotes_de(pg)
        plano.append(dict(modelo=modelo, cor=rnd.randrange(N_CORES) if modelo in ("Vila_Casa1", "Vila_Casa2", "Vila_Casa3", "Praca_Casa1", "Praca_Casa2") else 0,
                          x=round(cen[0], 3), y=round(cen[1], 3), yaw=round(yaw, 2), lotes=lts, grupo=g,
                          z=max((l["z"] for l in L if l["i"] in lts), default=0.0)))

    for c in vl_aprovadas:
        ocupado.append(pegada(c["modelo"], (c["x"], c["y"]), c["yaw"])); plano.append(c)
    for c in praca_aprovada:
        ocupado.append(pegada(c["modelo"], (c["x"], c["y"]), c["yaw"])); plano.append(c)

    # 1) especiais: varre as fileiras mais longas primeiro e põe no primeiro lugar em que cabe
    for g, lista in ESPECIAIS.items():
        if praca_aprovada and g == "PR": continue
        if vl_aprovadas and g == "VL": continue
        fils = sorted([v for k, v in fileiras.items() if B(k[0]) == g], key=lambda v: -len(v))
        for j, modelo in enumerate(lista):
            feito = False
            for fl in fils[j * 2:] + fils[:j * 2]:     # espalha: cada especial começa numa fileira diferente
                t0 = fl[0]["t"]
                s0 = min(l["c"][0] * t0[0] + l["c"][1] * t0[1] - l["w"] / 2 for l in fl)
                s1 = max(l["c"][0] * t0[0] + l["c"][1] * t0[1] + l["w"] / 2 for l in fl)
                s = s0 + (s1 - s0) * 0.3
                while s < s1:
                    r = tenta(modelo, fl, s, 0.2, fl[0]["g"])
                    if r: por(modelo, r[0], r[1], r[2], fl[0]["g"]); feito = True; break
                    s += 1.0
                if feito: break
            print("especial", modelo, "OK" if feito else "NÃO COUBE")

    # 2) comuns: anda por cada fileira enchendo da esquerda para a direita
    for k, fl in fileiras.items():
        g = k[0]; t0 = fl[0]["t"]
        if praca_aprovada and B(g) == "PR": continue
        if vl_aprovadas and B(g) == "VL": continue
        s = min(l["c"][0] * t0[0] + l["c"][1] * t0[1] - l["w"] / 2 for l in fl)
        s1 = max(l["c"][0] * t0[0] + l["c"][1] * t0[1] + l["w"] / 2 for l in fl)
        while s < s1 - 3:
            opcoes = COMUNS[B(g)][:]; rnd.shuffle(opcoes)
            opcoes.sort(key=lambda o: -o[1] * rnd.random())
            r = None
            for modelo, _ in opcoes:
                r = tenta(modelo, fl, s, rnd.uniform(*RECUO[B(g)]), g)
                if r: break
            if r:
                por(modelo, r[0], r[1], r[2], g); s += r[3] + rnd.uniform(*VAO[B(g)])
            else:
                s += 0.5

    # cores: evita vizinhos do mesmo modelo com a mesma cor
    for a in plano:
        viz = [b for b in plano if b is not a and b["modelo"] == a["modelo"] and math.hypot(a["x"] - b["x"], a["y"] - b["y"]) < 18]
        usadas = {b["cor"] for b in viz}
        livres = [c for c in range(N_CORES) if c not in usadas]
        if livres and a["cor"] in usadas: a["cor"] = rnd.choice(livres)

    # Laje Nova mais densa (Eduardo 16/10): fileiras de trás no fundo dos blocos, viela de 1,5 m atrás da fileira da frente.
    # Sorteio separado para não mexer no que já foi aprovado (Praça e fileira da frente).
    if FONTE == "bairros":
        r2 = random.Random(1717); n_tras = 0
        for passo in (1, 2):
            for k, fl in fileiras.items():
                g = k[0]
                if B(g) != "VL": continue
                t0 = fl[0]["t"]
                s = min(l["c"][0] * t0[0] + l["c"][1] * t0[1] - l["w"] / 2 for l in fl)
                s1 = max(l["c"][0] * t0[0] + l["c"][1] * t0[1] + l["w"] / 2 for l in fl)
                while s < s1 - 3:
                    opcoes = COMUNS["VL"][:]; r2.shuffle(opcoes)
                    r = None
                    for modelo, _ in opcoes:
                        r = tenta(modelo, fl, s, passo * (8.0 + 1.5), g)
                        if r: break
                    if r:
                        ocupado.append(r[2])
                        plano.append(dict(modelo=modelo, cor=r2.randrange(N_CORES), x=round(r[0][0], 3), y=round(r[0][1], 3), yaw=round(r[1], 2),
                                          lotes=[], grupo=g, z=fl[0]["z"], fileira=passo))
                        n_tras += 1; s += r[3] + r2.uniform(0.0, 0.4)
                    else:
                        s += 0.5
        print("fileiras de trás (Laje Nova):", n_tras)

    # Praça cheia (17/10): lotes do lado da Praça onde nenhuma casa da Praça coube (9–11 m de fundo) recebem casas da Vila
    # ("Casas da Vila neles"); sorteio próprio para não mexer no que já foi aprovado.
    if PRACA_CHEIA:
        r3 = random.Random(1718); n_vila = 0
        pegs0 = [pegada(c["modelo"], (c["x"], c["y"]), c["yaw"]) for c in plano]
        vaz = [l for l in L if B(l["g"]) == "PR" and not any(l["poly"].intersects(q) and l["poly"].intersection(q).area > 1.0 for q in pegs0)]
        uniao["PR"] = unary_union([l["poly"].buffer(0.5, join_style=2) for l in vaz]).buffer(-0.5, join_style=2).buffer(TOL)
        ESPECIAIS["PR"] = []
        for k, fl in fileiras.items():
            if B(k[0]) != "PR": continue
            fl = [l for l in fl if l in vaz]
            if not fl: continue
            t0 = fl[0]["t"]
            s = min(l["c"][0] * t0[0] + l["c"][1] * t0[1] - l["w"] / 2 for l in fl)
            s1 = max(l["c"][0] * t0[0] + l["c"][1] * t0[1] + l["w"] / 2 for l in fl)
            while s < s1 - 3:
                opcoes = COMUNS["VL"][:]; r3.shuffle(opcoes); r = None
                for modelo, _ in opcoes:
                    r = tenta(modelo, fl, s, r3.uniform(0.0, 0.3), "PR")
                    if r: break
                if r:
                    ocupado.append(r[2])
                    plano.append(dict(modelo=modelo, cor=r3.randrange(N_CORES), x=round(r[0][0], 3), y=round(r[0][1], 3), yaw=round(r[1], 2),
                                      lotes=lotes_de(r[2]), grupo="PR", z=0.0))
                    n_vila += 1; s += r[3] + r3.uniform(0.0, 0.4)
                else:
                    s += 0.5
        print("casas da Vila nos lotes da Praça sem casa:", n_vila)

    # lote "vazio" = nenhuma casa encosta nele (> 1 m²); lote tocado por uma casa vira quintal dela
    pegs = [pegada(c["modelo"], (c["x"], c["y"]), c["yaw"]) for c in plano]
    usados = {l["i"] for l in L if any(l["poly"].intersects(q) and l["poly"].intersection(q).area > 1.0 for q in pegs)}
    vazios = [l["i"] for l in L if l["i"] not in usados]
    cont = {}
    for p in plano: cont[p["modelo"]] = cont.get(p["modelo"], 0) + 1
    json.dump(dict(casas=plano, lotes_vazios=vazios,
                   lotes=[dict(i=l["i"], c=[round(v, 3) for v in l["c"]], f=l["f"], w=l["w"], d=l["d"], g=l["g"], z=l["z"], nome=l["nome"]) for l in L]),
              open(SAIDA, "w", encoding="utf-8"), indent=0)
    print("casas", len(plano), cont)
    print("lotes", len(L), "ocupados", len(usados), "vazios", len(vazios),
          "| VL vazios", sum(1 for l in L if l["i"] in vazios and B(l["g"]) == "VL"), "PR vazios", sum(1 for l in L if l["i"] in vazios and B(l["g"]) == "PR"))


main()
