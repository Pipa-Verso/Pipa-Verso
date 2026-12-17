# Ligações POR DENTRO dos bairros (07/10/2026, Eduardo: "liga as seis abrindo as quadras"). As 6 pontas sem saída:
#   Laje Nova: Viela (baixo), Rua Direita (baixo), fim da Rua Média (médio, 6 m), ponta oeste da Rua Alta (alto, 12 m)
#   Centro: NO_h1b (ponta oeste) e NE_h1b (ponta leste)
# Traçados (coordenadas da planta de cada bairro) com cota por vértice; confere prédios no caminho (faixa da rua + calçada)
# e escolhe, no Centro, entre o prolongamento reto e o desvio para o anel norte o que derruba menos.
# Saída: tools/malha/internas.json — ruas (pontos no mundo NOVO, cotas, largura) + prédios a tirar (nomes da planta).
import json, math, os, importlib.util
from shapely.geometry import LineString, box
PASTA = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.normpath(os.path.join(PASTA, "..", ".."))
spec = importlib.util.spec_from_file_location("ln", os.path.join(RAIZ, "tools", "laje_nova", "ln_planta.py")); LN = importlib.util.module_from_spec(spec)
try: spec.loader.exec_module(LN)
except Exception as e: print("planta da Laje Nova (só constantes):", e)
R = json.load(open(os.path.join(PASTA, "rede.json"), encoding="utf-8"))
def desloc(n): h, v = R["bairros_hoje"][n], R["bairros_novos"][n]; return v[0] - h[0], v[2] - h[2]
# ---- Laje Nova: px -> mundo novo; cota relativa + 0,28 (chão da Laje Nova no Unity)
dxL, dzL = desloc("Laje Nova")
def ln_m(p): return ((p[0] - 768) * 0.15 - 10.0 + dxL, (512 - p[1]) * 0.15 + 290.0 + dzL)
Z0L = 0.28
LAJE_RUAS = [   # (nome, pontos px, cotas, largura) — caixas dos prédios conferidas uma a uma (07/10)
    ("Rua_do_Patio", [(888, 421), (1000, 470), (1090, 480), (1135, 505), (1240, 505)], [6, 6, 6, 6, 6], 6.0),   # pátio -> fresta M12/M10
    ("Rampa_Direita", [(1240, 505), (1380, 520), (1470, 560), (1495, 620)], [6, 4, 2, 0], 5.5),             # desce 6 m até a Rua Direita
    ("Rua_do_Muro", [(1075, 640), (1250, 626), (1495, 624)], [0, 0, 0], 5.0),                                # pé do muro: Viela <-> Direita
    # anel no platô de 12 m: ponta oeste da Rua Alta -> oeste -> norte -> ao longo da borda norte (atrás de B1..B8) -> ponta norte
    ("Rua_Alta_Norte", [(505, 240), (300, 240), (62, 240), (62, -195), (1480, -195), (1480, 20)], [12, 12, 12, 12, 12, 12], 6.0),
]
pred_ln = {p[0]: box(*ln_m((p[1], p[4])), *ln_m((p[3], p[2]))) for p in LN.PREDIOS}
ruas = []; tirar = {"Laje Nova": [], "Centro": []}
for nome, pts, cotas, larg in LAJE_RUAS:
    W = [ln_m(p) for p in pts]; ln = LineString(W); faixa = ln.buffer(larg / 2 + 1.5).difference(LineString(W[:2]).buffer(1.0) if False else LineString())
    bate = [n for n, b in pred_ln.items() if b.intersects(faixa)]
    tirar["Laje Nova"] += bate
    ruas.append({"nome": nome, "pts": [list(map(lambda v: round(v, 2), w)) for w in W], "z": [Z0L + c for c in cotas], "larg": larg, "bairro": "Laje Nova"})
    comp = ln.length; dz = abs(cotas[0] - cotas[-1]); print(f"{nome}: {comp:.0f} m, desnível {dz} m ({100 * dz / comp:.0f} %), prédios no caminho: {bate}")
# ---- Centro: local -> mundo novo
C = json.load(open(os.path.join(RAIZ, "tools", "centro", "planta_centro.json"), encoding="utf-8"))
dxC, dzC = desloc("Centro"); cx, cz = 340.0 + dxC, 343.5 + dzC
def c_m(p): return (p[0] + cx, p[1] + cz)
torres = {t["nome"]: box(t["x0"], t["y0"], t["x1"], t["y1"]) for t in C["torres"]}
OPC = {
    "NO_h1b": [("reto", [(-47.84, 107.9), (-93.34, 107.9)]), ("norte", [(-44.0, 107.9), (-44.0, 153.66)])],
    "NE_h1b": [("norte", [(26.0, 107.9), (26.0, 153.66)])],   # nasce NO eixo da NE_h1b (a ponta dela além de x 26 sai: entrava na torre T3)   # x 26 (07/10): torre T3 começa em x 31,2 (3,5 + 1,2 + folga)
}
for rua, opcoes in OPC.items():
    melhor = None
    for tag, pts in opcoes:
        faixa = LineString(pts[1:] if len(pts) > 2 else pts).buffer(6.24 / 2 + 2.0).difference(LineString(pts[:2]).buffer(4.0)); bate = [n for n, b in torres.items() if b.intersects(faixa)]
        print(f"Centro {rua} ({tag}): torres no caminho {bate}")
        if melhor is None or len(bate) < len(melhor[2]): melhor = (tag, pts, bate)
    tag, pts, bate = melhor; tirar["Centro"] += bate
    ruas.append({"nome": f"{rua}_{tag}", "pts": [list(map(lambda v: round(v, 2), c_m(p))) for p in pts], "z": [0.02] * len(pts), "larg": 6.24, "bairro": "Centro"})
    print(f"  -> {rua}: {tag}")
json.dump({"ruas": ruas, "tirar": tirar}, open(os.path.join(PASTA, "internas.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("prédios a tirar:", tirar)
