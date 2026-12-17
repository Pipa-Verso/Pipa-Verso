# Ruas e prédios de DENTRO dos 6 bairros, num referencial só (07/10/2026, Eduardo: "organizar todas as ruas de todas as
# regiões ... padronizadas com o padrão da avenida, não pode ter prédios em cima das ruas"). Lê as definições dos geradores
# de cada bairro (não a malha antiga) e devolve EIXOS com classe do padrao_viario.py, já na posição NOVA da cidade.
#   Unity hoje = local + origem do bairro (tools/uniao/layout_aprovado.py); novo = hoje + (bairros_novos − bairros_hoje).
# Saída: tools/malha/ruas_bairros.json  {ruas: [{nome, bairro, classe, pts [[x, y]], z [..]}], predios: [{nome, bairro, pol [[x, y]]}]}
import json, math, os, sys, importlib.util
from shapely.geometry import Polygon, LineString, box
PASTA = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.normpath(os.path.join(PASTA, "..", ".."))
R = json.load(open(os.path.join(PASTA, "rede.json"), encoding="utf-8"))
def desloc(n): h, v = R["bairros_hoje"][n], R["bairros_novos"][n]; return v[0] - h[0], v[2] - h[2]
ORIGEM = {"Vila": (0.0, 0.0), "Laje Nova": (-10.0, 290.0), "Centro": (340.0, 343.5), "Arena": (371.0, 49.0),
          "Praça do Vento": (736.0, 151.0), "Parque Solto": (736.0, 439.0)}
def mundo(n, x, y):
    ox, oy = ORIGEM[n]; dx, dy = desloc(n); return [round(x + ox + dx, 3), round(y + oy + dy, 3)]
ruas, predios = [], []
def rua(nome, bairro, classe, pts_local, z, fechada=False):
    pts = [mundo(bairro, x, y) for x, y in pts_local]
    if fechada and pts[0] != pts[-1]: pts.append(pts[0])
    zs = z if isinstance(z, list) else [z] * len(pts)
    ruas.append({"nome": nome, "bairro": bairro, "classe": classe, "pts": pts, "z": [round(v, 3) for v in zs], "fechada": fechada})
def predio(nome, bairro, pol_local, base=0.0):
    predios.append({"nome": nome, "bairro": bairro, "pol": [mundo(bairro, x, y) for x, y in pol_local], "base": base})
def ret(x0, y0, x1, y1): return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]

# ---------------- Vila do Relo: a avenida de 14 m (x −90..90, z 58..72) = coletora 2+2; prédios de predios_lista.json
rua("Vila_Avenida", "Vila", "coletora2", [(-95.0, 65.9), (90.0, 65.0)], 0.03)   # 07/10: emenda direto na avenida da cidade (que termina em -95)
for p in json.load(open(os.path.join(RAIZ, "tools", "predios_lista.json"), encoding="utf-8")):
    for k, (cx, cz, sx, sz) in enumerate(p["caixas"]):
        predio(f"Vila_{p['id']}_{k}", "Vila", ret(cx - sx / 2, cz - sz / 2, cx + sx / 2, cz + sz / 2), p.get("topo", 0) - p.get("altura", 0))

# ---------------- Laje Nova: linhas.json (m locais, z = cota) + as ligações por dentro (internas.json, já no mundo novo)
LNL = json.load(open(os.path.join(RAIZ, "tools", "laje_nova", "linhas.json"), encoding="utf-8"))
CL_LN = {"Rua_Alta": "local", "Rua_Media": "local", "Rua_Baixa": "local", "Rua_Viela": "mao_unica", "Rua_Direita": "mao_unica", "Rampa_S": "mao_unica"}
for nome, v in LNL.items():
    rua("LN_" + nome, "Laje Nova", CL_LN.get(nome, "local"), [(p[0], p[1]) for p in v["pts"]], [p[2] + 0.25 for p in v["pts"]])
INT = json.load(open(os.path.join(PASTA, "internas.json"), encoding="utf-8"))
for r_ in INT["ruas"]:
    cl = "mao_unica" if r_["larg"] < 6.0 else "local"
    ruas.append({"nome": r_["nome"], "bairro": r_["bairro"], "classe": cl, "pts": r_["pts"], "z": r_["z"], "fechada": False})
sys.path.insert(0, os.path.join(RAIZ, "tools", "laje_nova"))
spec = importlib.util.spec_from_file_location("ln_planta", os.path.join(RAIZ, "tools", "laje_nova", "ln_planta.py")); LN = importlib.util.module_from_spec(spec)
spec.loader.exec_module(LN)
tirar_ln = set(INT["tirar"]["Laje Nova"])
for p in LN.predios_ajustados():
    nome, x0, y0, x1, y1, zb = p[:6]
    if nome in tirar_ln: continue
    predio("LN_" + nome, "Laje Nova", ret(x0, y0, x1, y1), zb + 0.25)

# ---------------- Centro: planta_centro.json (retângulos das ruas, m locais). Bulevar de 3 pistas -> UMA avenida padrão
#                  (2+2 faixas + canteiro) no eixo do bulevar; Av. Central -> avenida padrão; o resto = local
PC = json.load(open(os.path.join(RAIZ, "tools", "centro", "planta_centro.json"), encoding="utf-8"))
bul = [r_ for r_ in PC["ruas"] if r_["nome"].startswith("Bulevar")]
yb = (min(r_["y0"] for r_ in bul) + max(r_["y1"] for r_ in bul)) / 2
rua("Centro_Bulevar", "Centro", "avenida", [(PC["limites"]["x0"], yb), (PC["limites"]["x1"], yb)], 0.02)
for r_ in PC["ruas"]:
    if r_["nome"].startswith("Bulevar"): continue
    cl = "avenida" if r_["tipo"] == "avenida" else "local"
    if r_["eixo"] == "h": yc = (r_["y0"] + r_["y1"]) / 2; pts = [(r_["x0"], yc), (r_["x1"], yc)]
    else: xc = (r_["x0"] + r_["x1"]) / 2; pts = [(xc, r_["y0"]), (xc, r_["y1"])]
    if r_["nome"] == "SO_v3":          # 07/10: entre a SO_v3 e a Av. Central só cabem 25,2 m e a torre T11 tem 16,1: mão única
        cl = "mao_unica"; pts = [(x - 0.5, y) for x, y in pts]   # (3,5 m), eixo 0,5 m a oeste — torre e prédios da Q7 com 1,2 m de calçada
    # 07/10 ajuste fino: ruas do sul ALINHADAS com as do norte do outro lado do bulevar (cruzamento em cruz, sem degrau)
    ALINHA = ({"NO_v1": ("x", -106.34), "NE_v1": ("x", 102.7), "SO_h3": ("y", -59.8)} if True else
              {"SO_v1": ("x", -93.34), "SE_v1": ("x", 98.28), "SO_h3": ("y", -59.8)})
    if r_["nome"] in ALINHA:
        eixo_, val = ALINHA[r_["nome"]]; pts = [(val, y) for x, y in pts] if eixo_ == "x" else [(x, val) for x, y in pts]
        if r_["nome"] == "SO_h3": pts = [((-106.34 if True else -93.34), val), (pts[1][0], val)]          # começa na SO_v1 nova
    if r_["nome"] == "SO_v2": pts = [(pts[0][0], -59.8), (pts[1][0], pts[1][1])]  # nasce na SO_h3 nova
    if r_["nome"] in ("SO_h2", "SO_h5", "SO_h1"): pts = [(pts[0][0], pts[0][1]), (pts[1][0], pts[1][1])]
    rua("Centro_" + r_["nome"], "Centro", cl, pts, 0.02)
CD = json.load(open(os.path.join(RAIZ, "tools", "centro", "centro_dados.json"), encoding="utf-8"))
tirar_c = set(INT["tirar"]["Centro"])
for p in CD["predios"]: predio("Centro_" + p["nome"], "Centro", ret(p["x0"], p["y0"], p["x1"], p["y1"]), 0.15)
_ja = {p["nome"] for p in CD["predios"]} | {p["nome"].replace("Torre_", "", 1) for p in CD["predios"]}
for t in PC["torres"]:
    if t["nome"] in tirar_c or t["nome"] in _ja: continue
    predio("Centro_" + t["nome"], "Centro", ret(t["x0"], t["y0"], t["x1"], t["y1"]), 0.15)

# ---------------- Arena: anel = casco convexo (plataforma elíptica + praça) deslocado 3..17 m -> eixo a 10 m (coletora 14 m)
EXT_A, EXT_B = 116.0, 98.0
def elipse(a, b, g0, g1, n): return [(a * math.cos(math.radians(g0 + (g1 - g0) * i / n)), b * math.sin(math.radians(g0 + (g1 - g0) * i / n))) for i in range(n + 1)]
PLATA = [(-41, -95), (41, -95)] + elipse(EXT_A, EXT_B, -62, 242, 76)[:-1] + [(EXT_A * math.cos(math.radians(242)), EXT_B * math.sin(math.radians(242)))]
PRACA = [(-150, -116), (-100, -127), (-55, -132), (0, -133), (55, -132), (100, -127), (150, -116), (150, 5), (-150, 5)]
casco = Polygon(PLATA + PRACA).convex_hull
eixo_arena = casco.buffer(10.0, join_style="mitre", mitre_limit=10.0).exterior.simplify(0.05)
rua("Arena_Anel", "Arena", "coletora", list(eixo_arena.coords), 0.0, fechada=True)

# ---------------- Praça do Vento: anel em volta do quarteirão (eixos ±150,8 x ±89,64), cantos com raio 12 m; casas do contorno
pq = Polygon(ret(-150.8, -89.64, 150.8, 91.9))   # norte 2,26 m para fora: o Hall da Fama vai até y 86,9 (pista 3,5 + 1,2 de calçada).buffer(-12.0, join_style="mitre").buffer(12.0, join_style="round", quad_segs=6)
rua("Praca_Anel", "Praça do Vento", "local", list(pq.exterior.coords), 0.02, fechada=True)
PB = json.load(open(os.path.join(PASTA, "predios_blend.json"), encoding="utf-8"))
for n_, (x0, x1, y0, y1) in PB["Praça do Vento"].items(): predio("Praca_" + n_, "Praça do Vento", ret(x0, y0, x1, y1), 0.10)
PP = json.load(open(os.path.join(RAIZ, "cenarios", "Mapa Relo City", "Praça do vento", "gerado", "planta.json"), encoding="utf-8"))
for n_, c in PP["construcoes"].items(): predio("Praca_" + n_, "Praça do Vento", ret(c["x0"], c["y0"], c["x1"], c["y1"]), 0.10)

# ---------------- Parque Solto: anel de 14 m (eixos ±160 x ±110) = coletora, cantos com raio 14 m; prédios do contorno
pk = Polygon(ret(-160.0, -110.0, 160.0, 110.0)).buffer(-14.0, join_style="mitre").buffer(14.0, join_style="round", quad_segs=6)
rua("Parque_Anel", "Parque Solto", "coletora", list(pk.exterior.coords), 0.03, fechada=True)
for n_, (x0, x1, y0, y1) in PB["Parque Solto"].items(): predio("Parque_" + n_, "Parque Solto", ret(x0, y0, x1, y1), 0.15)

json.dump({"ruas": ruas, "predios": predios}, open(os.path.join(PASTA, "ruas_bairros.json"), "w", encoding="utf-8"), ensure_ascii=False)
from collections import Counter
print("ruas:", len(ruas), Counter(r_["classe"] for r_ in ruas), "| prédios:", len(predios), Counter(p["bairro"] for p in predios))
