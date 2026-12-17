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
SAIDA = os.path.join(AQUI, "plano_quadras.json")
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
N_CORES = 6
TOL = 0.1           # folga de encaixe dentro dos lotes (m)
JUNTA = {"VL": 0.5, "PR": 1.5}  # fecha vãos entre lotes: Vila/Laje só o vão de 0,8 m; Praça também o vão de fundo (até 3 m)
VAO = {"VL": (0.0, 0.4), "PR": (0.8, 2.0)}   # vão lateral entre casas: vila colada, Praça com recuo
RECUO = {"VL": (0.0, 0.3), "PR": (0.0, 0.1)} # recuo da fachada em relação à frente do lote


def dist_bairro(x, z, b):
    x0, x1, z0, z1 = b
    return math.hypot(max(x0 - x, 0, x - x1), max(z0 - z, 0, z - z1))


def main():
    lotes = json.load(open(LOTES, encoding="utf-8"))["_casas"]
    cat = json.load(open(CATALOGO, encoding="utf-8"))
    L = []
    for i, (x, z, fx, fz, w, d) in enumerate(lotes):
        bx, by = x, z                        # Blender (mesmo sistema do Malha_Viaria.blend)
        f = (fx, fz); n = math.hypot(*f); f = (f[0] / n, f[1] / n)
        t = (-f[1], f[0])                    # eixo da rua (largura do lote)
        cs = [(bx + f[0] * a * d / 2 + t[0] * b * w / 2, by + f[1] * a * d / 2 + t[1] * b * w / 2) for a, b in ((1, 1), (1, -1), (-1, -1), (-1, 1))]
        g = GRUPO[min(BAIRROS, key=lambda k: dist_bairro(x, z, BAIRROS[k]))]
        L.append(dict(i=i, c=(bx, by), f=f, t=t, w=w, d=d, poly=Polygon(cs), g=g))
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

    uniao = {g: unary_union([l["poly"].buffer(JUNTA[g], join_style=2) for l in L if l["g"] == g]).buffer(-JUNTA[g], join_style=2).buffer(TOL) for g in ("VL", "PR")}

    # especiais grandes podem juntar também pelo vão de fundo (até 3 m)
    uniao_esp = {g: unary_union([l["poly"].buffer(1.5, join_style=2) for l in L if l["g"] == g]).buffer(-1.5, join_style=2).buffer(TOL) for g in ("VL", "PR")}

    def pegada(modelo, centro, yaw):
        lx, ly = cat[modelo]["tam"][0], cat[modelo]["tam"][1]
        p = Polygon([(-lx / 2, -ly / 2), (lx / 2, -ly / 2), (lx / 2, ly / 2), (-lx / 2, ly / 2)])
        p = affinity.rotate(p, yaw, origin=(0, 0)); return affinity.translate(p, *centro)

    def tenta(modelo, fil_lotes, s, recuo, g):
        for fl in [FRENTE[modelo]] + FRENTE_ALT.get(modelo, []):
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
        if not (uniao_esp if modelo in ESPECIAIS[g] else uniao)[g].contains(pg): return None
        if any(pg.intersects(o) and pg.intersection(o).area > 0.05 for o in ocupado): return None
        return (cx, cy), yaw, pg, largura

    def lotes_de(pg):
        return [l["i"] for l in L if l["poly"].intersection(pg).area > 0.25 * l["poly"].area]

    def por(modelo, cen, yaw, pg, g):
        ocupado.append(pg)
        plano.append(dict(modelo=modelo, cor=rnd.randrange(N_CORES) if modelo in ("Vila_Casa1", "Vila_Casa2", "Vila_Casa3", "Praca_Casa1", "Praca_Casa2") else 0,
                          x=round(cen[0], 3), y=round(cen[1], 3), yaw=round(yaw, 2), lotes=lotes_de(pg), grupo=g))

    # 1) especiais: varre as fileiras mais longas primeiro e põe no primeiro lugar em que cabe
    for g, lista in ESPECIAIS.items():
        fils = sorted([v for k, v in fileiras.items() if k[0] == g], key=lambda v: -len(v))
        for j, modelo in enumerate(lista):
            feito = False
            for fl in fils[j * 2:] + fils[:j * 2]:     # espalha: cada especial começa numa fileira diferente
                t0 = fl[0]["t"]
                s0 = min(l["c"][0] * t0[0] + l["c"][1] * t0[1] - l["w"] / 2 for l in fl)
                s1 = max(l["c"][0] * t0[0] + l["c"][1] * t0[1] + l["w"] / 2 for l in fl)
                s = s0 + (s1 - s0) * 0.3
                while s < s1:
                    r = tenta(modelo, fl, s, 0.2, g)
                    if r: por(modelo, r[0], r[1], r[2], g); feito = True; break
                    s += 1.0
                if feito: break
            print("especial", modelo, "OK" if feito else "NÃO COUBE")

    # 2) comuns: anda por cada fileira enchendo da esquerda para a direita
    for k, fl in fileiras.items():
        g = k[0]; t0 = fl[0]["t"]
        s = min(l["c"][0] * t0[0] + l["c"][1] * t0[1] - l["w"] / 2 for l in fl)
        s1 = max(l["c"][0] * t0[0] + l["c"][1] * t0[1] + l["w"] / 2 for l in fl)
        while s < s1 - 3:
            opcoes = COMUNS[g][:]; rnd.shuffle(opcoes)
            opcoes.sort(key=lambda o: -o[1] * rnd.random())
            r = None
            for modelo, _ in opcoes:
                r = tenta(modelo, fl, s, rnd.uniform(*RECUO[g]), g)
                if r: break
            if r:
                por(modelo, r[0], r[1], r[2], g); s += r[3] + rnd.uniform(*VAO[g])
            else:
                s += 0.5

    # cores: evita vizinhos do mesmo modelo com a mesma cor
    for a in plano:
        viz = [b for b in plano if b is not a and b["modelo"] == a["modelo"] and math.hypot(a["x"] - b["x"], a["y"] - b["y"]) < 18]
        usadas = {b["cor"] for b in viz}
        livres = [c for c in range(N_CORES) if c not in usadas]
        if livres and a["cor"] in usadas: a["cor"] = rnd.choice(livres)

    usados = {i for p in plano for i in p["lotes"]}
    vazios = [l["i"] for l in L if l["i"] not in usados]
    cont = {}
    for p in plano: cont[p["modelo"]] = cont.get(p["modelo"], 0) + 1
    json.dump(dict(casas=plano, lotes_vazios=vazios,
                   lotes=[dict(i=l["i"], c=[round(v, 3) for v in l["c"]], f=l["f"], w=l["w"], d=l["d"], g=l["g"]) for l in L]),
              open(SAIDA, "w", encoding="utf-8"), indent=0)
    print("casas", len(plano), cont)
    print("lotes", len(L), "ocupados", len(usados), "vazios", len(vazios),
          "| VL vazios", sum(1 for l in L if l["i"] in vazios and l["g"] == "VL"), "PR vazios", sum(1 for l in L if l["i"] in vazios and l["g"] == "PR"))


main()
