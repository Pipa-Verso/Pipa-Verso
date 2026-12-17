# Plantas técnicas do Centro (PNG) a partir de tools/centro/centro_dados.json. Identificadores só aqui (não nas vistas limpas).
import json, math, os
from PIL import Image, ImageDraw, ImageFont
AQUI = os.path.dirname(os.path.abspath(__file__))
D = json.load(open(os.path.join(AQUI, "centro_dados.json"), encoding="utf-8"))
SAIDA = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Centro\planta"
os.makedirs(SAIDA, exist_ok=True)
L = D["limites"]; S = 4.0; MARG = 60; LEG = 420
W = int((L["x1"] - L["x0"]) * S) + 2 * MARG + LEG; H = int((L["y1"] - L["y0"]) * S) + 2 * MARG
def P(x, y): return (MARG + (x - L["x0"]) * S, MARG + (L["y1"] - y) * S)
def R(x0, x1, y0, y1): a = P(x0, y1); b = P(x1, y0); return [a[0], a[1], b[0], b[1]]
try:
    F = ImageFont.truetype("arial.ttf", 14); FB = ImageFont.truetype("arialbd.ttf", 18); FP = ImageFont.truetype("arial.ttf", 11)
except Exception:
    F = FB = FP = ImageFont.load_default()

def base(titulo):
    im = Image.new("RGB", (W, H), (245, 243, 238)); d = ImageDraw.Draw(im, "RGBA")
    d.rectangle(R(L["x0"], L["x1"], L["y0"], L["y1"]), fill=(225, 220, 210), outline=(80, 80, 80), width=2)
    for r in D["ruas"]: d.rectangle(R(r["x0"], r["x1"], r["y0"], r["y1"]), fill=(95, 98, 104))
    for c in D["canteiros"]: d.rectangle(R(c["x0"], c["x1"], c["y0"], c["y1"]), fill=(110, 165, 90))
    # régua (50 m), norte e vento
    x0, y0 = MARG, H - 30; d.rectangle([x0, y0, x0 + 50 * S, y0 + 8], fill=(0, 0, 0)); d.text((x0, y0 - 18), "0        25        50 m", fill=(0, 0, 0), font=F)
    nx, ny = W - LEG + 40, 60; d.polygon([(nx, ny - 30), (nx - 12, ny + 10), (nx + 12, ny + 10)], fill=(0, 0, 0)); d.text((nx - 6, ny + 14), "N", fill=(0, 0, 0), font=FB)
    vx, vy = D["vento_global"]["vetor_blender"]; cx, cy = W - LEG + 140, 60
    d.line([cx - vx * 35, cy + vy * 35, cx + vx * 35, cy - vy * 35], fill=(30, 90, 220), width=5)
    d.polygon([(cx + vx * 35, cy - vy * 35), (cx + vx * 20 - vy * 10, cy - vy * 20 - vx * 10), (cx + vx * 20 + vy * 10, cy - vy * 20 + vx * 10)], fill=(30, 90, 220))
    d.text((cx + 45, cy - 20), "vento do jogo\n7 m/s a 20 m\ndireção 20°", fill=(30, 90, 220), font=F)
    d.text((W - LEG + 20, 120), titulo, fill=(0, 0, 0), font=FB)
    return im, d

def legenda(d, itens, y=160):
    for cor, txt, forma in itens:
        x = W - LEG + 20
        if forma == "ret": d.rectangle([x, y, x + 26, y + 16], fill=cor, outline=(40, 40, 40))
        elif forma == "lin": d.line([x, y + 8, x + 26, y + 8], fill=cor, width=5)
        else: d.ellipse([x + 6, y + 2, x + 20, y + 16], fill=cor)
        d.text((x + 36, y), txt, fill=(0, 0, 0), font=F); y += 26
    return y

# ---------------- planta 1: construções, alturas, acessos, interiores
im, d = base("Centro Reelo — planta técnica\nconstruções, alturas e acessos")
def cor_altura(h):
    t = max(0.0, min(1.0, (h - 4) / 90)); return (int(250 - 120 * t), int(235 - 150 * t), int(200 - 140 * t))
for p in D["predios"]:
    terr = p["nome"].startswith("Terraco_")
    d.rectangle(R(p["x0"], p["x1"], p["y0"], p["y1"]), fill=(150, 200, 235) if terr else cor_altura(p["altura"]), outline=(60, 60, 60))
    cx, cy = P((p["x0"] + p["x1"]) / 2, (p["y0"] + p["y1"]) / 2)
    d.text((cx - 10, cy - 6), f"{p['altura']:.0f}", fill=(0, 0, 0), font=FP)
for i in D["interiores"]:
    d.rectangle(R(i["x0"], i["x1"], i["y0"], i["y1"]), outline=(200, 30, 120), width=4)
    a = P(i["x0"], i["y1"]); d.text((a[0] + 4, a[1] + 4), {"LojaPipas": "Loja de pipas", "LojaRoupas": "Loja de roupas", "Lanchonete": "Lanchonete", "Oficina": "Oficina", "SedeLinhaFrente": "Sede Linha de Frente"}[i["tipo"]], fill=(200, 30, 120), font=FB)
for e in D["escadas_mao"]:
    x, y = P(e["x"], e["y"]); d.ellipse([x - 4, y - 4, x + 4, y + 4], fill=(230, 120, 0))
for e in D["escadas_laje"]:
    for s in e["segmentos"]:
        if not s["lance"]: continue
        a = P(s["ax"], s["ay"]); b = P(s["ax"] + s["dx"] * s["comp"], s["ay"] + s["dy"] * s["comp"])
        d.line([a, b], fill=(20, 120, 60), width=6)
legenda(d, [((250, 235, 200), "prédio baixo (número = altura em m)", "ret"), ((130, 85, 60), "torre alta", "ret"),
            ((150, 200, 235), "terraço acessível (3 ou 6 m)", "ret"), ((230, 120, 0), "escada de agarrar (111)", "pt"),
            ((20, 120, 60), "escada de laje dos terraços", "lin"), ((200, 30, 120), "interior construído", "lin"),
            ((95, 98, 104), "rua / avenida", "ret"), ((110, 165, 90), "canteiro do bulevar", "ret")])
im.save(os.path.join(SAIDA, "planta_tecnica_construcoes.png"))

# ---------------- planta 2: vento, pontos de pipa e rotas
im, d = base("Centro Reelo — vento, pipa e rotas")
for p in D["predios"]: d.rectangle(R(p["x0"], p["x1"], p["y0"], p["y1"]), fill=(200, 196, 188), outline=(120, 120, 120))
CORV = {"abrigo": (40, 170, 90, 70), "corredor": (40, 110, 255, 90), "esquina": (255, 130, 20, 150)}
for v in sorted(D["vento"], key=lambda v: {"abrigo": 0, "corredor": 1, "esquina": 2}[v["tipo"]]):
    cx, cy = v["centro"][0], v["centro"][1]; sx, sy = v["tamanho"][0] / 2, v["tamanho"][1] / 2; a = math.radians(v["giro_z_graus"])
    pts = [(cx + x * math.cos(a) - y * math.sin(a), cy + x * math.sin(a) + y * math.cos(a)) for x, y in ((-sx, -sy), (sx, -sy), (sx, sy), (-sx, sy))]
    d.polygon([P(*q) for q in pts], fill=CORV[v["tipo"]])
CORR = {"Rota_direta_NS": (220, 30, 30), "Rota_direta_LO": (160, 20, 160), "Rota_alternativa_ruas_oeste": (240, 150, 0), "Rota_alternativa_leste": (0, 150, 160)}
for r in D["rotas"]: d.line([P(*q) for q in r["pontos"]], fill=CORR[r["nome"]], width=5)
for p in D["pontos_pipa"]:
    x, y = P(p["x"], p["y"]); cor = (20, 120, 220) if p["tipo"] == "terraço" else (230, 40, 40)
    d.polygon([(x, y - 11), (x - 9, y + 7), (x + 9, y + 7)], fill=cor, outline=(0, 0, 0))
yl = legenda(d, [(CORV["abrigo"], "abrigo (esteira de prédio ≥ 12 m, até 2×H)", "ret"), (CORV["corredor"], "corredor (rua a ≤ 35° do vento, H médio ≥ 15 m)", "ret"),
                 (CORV["esquina"], "esquina de torre ≥ 40 m (rajada)", "ret"), ((230, 40, 40), "ponto de pipa no chão", "pt"), ((20, 120, 220), "ponto de pipa em terraço", "pt")])
for r in D["rotas"]:
    d.line([W - LEG + 20, yl + 8, W - LEG + 46, yl + 8], fill=CORR[r["nome"]], width=5)
    d.text((W - LEG + 56, yl), f"{r['nome'].replace('Rota_', '').replace('_', ' ')}: {r['comprimento_m']:.0f} m = {r['tempo_correndo_s']:.0f} s correndo", fill=(0, 0, 0), font=F); yl += 26
im.save(os.path.join(SAIDA, "planta_vento_pipa_rotas.png"))
print("plantas salvas em", SAIDA)
