# Planta técnica da Praça do Vento: captura superior do MESMO modelo 3D + rótulos, cotas, rota direta e zona de voo.
import os, json
from PIL import Image, ImageDraw, ImageFont
AQUI = os.path.dirname(os.path.abspath(__file__))
GER = os.path.normpath(os.path.join(AQUI, "..", "..", "cenarios", "Mapa Relo City", "Praça do vento", "gerado"))
P = json.load(open(os.path.join(GER, "planta.json"), encoding="utf-8"))
im = Image.open(os.path.join(AQUI, "fotos", "C1_superior.png")).convert("RGB")
W, H = im.size; ORTO = 338.0; CX, CY = -1.1, -8.1; S = ORTO / W
def px(x, y): return ((x - CX) / S + W / 2, H / 2 - (y - CY) / S)
d = ImageDraw.Draw(im, "RGBA")
try: f = ImageFont.truetype("arialbd.ttf", 18); f2 = ImageFont.truetype("arial.ttf", 15)
except Exception: f = f2 = ImageFont.load_default()
def rot(x, y, t, c=(255, 255, 255)):
    X, Y = px(x, y); w = d.textlength(t, font=f)
    d.rectangle([X - w / 2 - 5, Y - 12, X + w / 2 + 5, Y + 12], fill=(0, 0, 0, 170)); d.text((X - w / 2, Y - 10), t, font=f, fill=c)
# zona de voo livre (campão) e setores de vento
camp = [px(x, y) for x, y in P["campao"]]
d.polygon(camp, outline=(80, 200, 255, 255), fill=(80, 200, 255, 40))
rot(0, -5, "CAMPÃO — zona de voo livre (sem árvores/postes) · platô +0,375 m", (160, 230, 255))
for i, (x, y) in enumerate([(-50, 0), (0, -20), (0, 15), (50, 5), (-25, 30), (30, -35)]):
    X, Y = px(x, y); d.ellipse([X - 7, Y - 7, X + 7, Y + 7], fill=(255, 220, 0, 255)); d.text((X + 9, Y - 9), f"L{i + 1}", font=f2, fill=(255, 240, 120))
# rota direta cronometrável (rua sul -> rua norte pelo eixo do acesso)
ROTA = [(-8.0, -89.6), (-9.0, -54.6), (-1.0, 41.0), (15.5, 57.0), (15.5, 86.0), (15.5, 89.6)]
pts = [px(x, y) for x, y in ROTA]
d.line(pts, fill=(255, 60, 60, 255), width=5)
rot(-35, -70, "rota direta rua sul → rua norte ≈ 187 m ≈ 93 s andando (2,0 m/s)", (255, 160, 160))
for k, c in P["construcoes"].items():
    nome = {"Hall": "HALL DA FAMA", "Pavilhao": "Inscrição", "Skate": "SKATE", "Quadra": "BASQUETE", "Vestiario": "vestiário",
            "Barraca1": "cachorro-quente", "Barraca2": "bebidas", "Barraca3": "conserto de pipa", "Pergolado": "pergolado",
            "Zeladoria": "zeladoria/banheiros", "Jardineira": "jardineira"}[k]
    rot((c["x0"] + c["x1"]) / 2, (c["y0"] + c["y1"]) / 2, nome)
rot(-104, -66, "praça redonda")
rot(-8, -96, "ACESSO PRINCIPAL", (255, 230, 150))
# cotas
x0, x1, y0, y1 = P["praca"]["x0"], P["praca"]["x1"], P["praca"]["y0"], P["praca"]["y1"]
A, B = px(x0, y1 + 13), px(x1, y1 + 13); d.line([A, B], fill=(255, 255, 255), width=2)
rot(0, y1 + 13, f"quarteirão da praça {x1 - x0:.1f} m", (255, 255, 255))
A, B = px(x1 + 13, y0), px(x1 + 13, y1); d.line([A, B], fill=(255, 255, 255), width=2)
rot(x1 + 13, 0, f"{y1 - y0:.1f} m")
# barra de escala
X0b, Yb = 40, H - 40; L = 50 / S
d.rectangle([X0b - 8, Yb - 34, X0b + L + 70, Yb + 14], fill=(0, 0, 0, 170)); d.line([X0b, Yb, X0b + L, Yb], fill=(255, 255, 255), width=4)
d.text((X0b, Yb - 28), "50 m", font=f, fill=(255, 255, 255)); d.text((X0b + L + 8, Yb - 10), "N ↑", font=f, fill=(255, 255, 255))
saida = os.path.join(GER, "planta_tecnica.png"); im.save(saida); print(saida)
