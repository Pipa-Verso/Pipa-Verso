# Planta do Centro Reelo lida da vista de cima (WhatsApp 13.50.00, 1268x1241 px).
# Escala: 0,26 m/px -> 330 x 323 m (correr 5,2 m/s x 60 s = 312 m de travessia).
# Eixos: X = (px - 634)*S (leste), Y = (620 - py)*S (norte). Gera planta_centro.json + sobreposição png.
import json, os
S = 0.26
CX, CY = 634, 620
def X(px): return round((px - CX) * S, 2)
def Y(py): return round((CY - py) * S, 2)

ruas = []   # (nome, eixo 'v'|'h', centro_px, w_px, de_px, ate_px, tipo)
# anel externo
ruas += [("Anel_N", "h", 29, 24, 0, 1268, "rua"), ("Anel_S", "h", 1218, 24, 0, 1268, "rua"),
         ("Anel_O", "v", 20, 24, 29, 1218, "rua"), ("Anel_L", "v", 1248, 24, 29, 1218, "rua")]
# avenida central (norte-sul), 4 faixas
ruas += [("Av_Central", "v", 627, 70, 29, 1218, "avenida")]
# bulevar (leste-oeste): 3 pistas + 2 canteiros com palmeiras
ruas += [("Bulevar_A", "h", 435, 30, 0, 1268, "pista"), ("Bulevar_B", "h", 495, 26, 0, 1268, "pista"),
         ("Bulevar_C", "h", 539, 18, 0, 1268, "pista")]
canteiros = [("Canteiro_1", 450, 480), ("Canteiro_2", 508, 530)]   # faixas y px (altura total)
# metade norte (NO e NE espelhado em x' = 1254 - x)
ruas += [("NO_v1", "v", 275, 24, 29, 420, "rua"), ("NO_h1a", "h", 205, 24, 20, 275, "rua"), ("NO_h1b", "h", 205, 24, 450, 627, "rua"),
         ("NE_v1", "v", 1012, 24, 29, 420, "rua"), ("NE_h1a", "h", 205, 24, 1012, 1248, "rua"), ("NE_h1b", "h", 205, 24, 627, 760, "rua")]
# metade sul (SO) e espelho (SE)
so = [("SO_v1", "v", 225, 24, 548, 1010), ("SO_v2", "v", 408, 24, 662, 892), ("SO_v3", "v", 515, 24, 778, 1010),
      ("SO_h1", "h", 662, 24, 20, 408), ("SO_h2", "h", 850, 24, 20, 225), ("SO_h3", "h", 892, 24, 225, 408),
      ("SO_h4", "h", 778, 24, 408, 627), ("SO_h5", "h", 1010, 24, 20, 627)]
for n, e, c, w, a, b in so:
    ruas.append((n, e, c, w, a, b, "rua"))
    if e == "v":
        ruas.append((n.replace("SO", "SE"), e, 1254 - c, w, a, 778 if n == "SO_v2" else b, "rua"))
    elif n != "SO_h3":
        ruas.append((n.replace("SO", "SE"), e, c, w, 1254 - b, 1254 - a, "rua"))

# torres (marcos): base em px (x0,x1,y0,y1), andares, estilo
torres = [
    ("T1_NO_torre_bege", 322, 425, 205, 300, 28, "bege_bandas"),
    ("T2_NO_torre_vidro_media", 135, 210, 262, 322, 15, "vidro_cinza"),
    ("T3_NE_torre_vidro_escura", 754, 844, 210, 315, 30, "vidro_escuro"),
    ("T4_NE_torre_jardim", 904, 985, 272, 350, 20, "bege_bandas"),
    ("T5_NE_torre_baixa", 680, 748, 290, 380, 12, "cinza_janelas"),
    ("T6_SO_torre_bulevar", 250, 350, 566, 660, 24, "bege_bandas"),
    ("T7_SO_torre_azul", 420, 520, 640, 715, 15, "vidro_cinza"),
    ("T8_SE_torre_redonda", 895, 975, 590, 662, 22, "redonda"),
    ("T9_SE_torre_escura", 1065, 1175, 695, 790, 18, "vidro_escuro"),
    ("T10_SE_torre_bege_sul", 880, 990, 885, 995, 20, "bege_bandas"),
    ("T11_SO_torre_leste", 528, 590, 862, 990, 16, "bege_bandas"),
    ("T12_SE_torre_av", 690, 780, 685, 760, 18, "cinza_janelas"),
]

def faixa(r):
    n, e, c, w, a, b, t = r
    if e == "v":
        return dict(nome=n, eixo="v", x0=X(c - w / 2), x1=X(c + w / 2), y0=Y(b), y1=Y(a), tipo=t)
    return dict(nome=n, eixo="h", x0=X(a), x1=X(b), y0=Y(c + w / 2), y1=Y(c - w / 2), tipo=t)

planta = dict(escala_m_por_px=S, limites=dict(x0=X(0), x1=X(1268), y0=Y(1241), y1=Y(0)),
              ruas=[faixa(r) for r in ruas],
              canteiros=[dict(nome=n, x0=X(0), x1=X(1268), y0=Y(b), y1=Y(a)) for n, a, b in canteiros],
              torres=[dict(nome=n, x0=X(x0), x1=X(x1), y0=Y(y1), y1=Y(y0), andares=f, estilo=s) for n, x0, x1, y0, y1, f, s in torres])
aqui = os.path.dirname(os.path.abspath(__file__))
json.dump(planta, open(os.path.join(aqui, "planta_centro.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
print("ruas", len(planta["ruas"]), "torres", len(torres), "limites", planta["limites"])

# sobreposição na imagem de referência
try:
    from PIL import Image, ImageDraw
    ref = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Centro\WhatsApp Image 2026-09-30 at 13.50.00.jpeg"
    im = Image.open(ref).convert("RGBA"); ov = Image.new("RGBA", im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(ov)
    for n, e, c, w, a, b, t in ruas:
        col = (255, 0, 0, 110) if t == "rua" else (255, 160, 0, 110)
        if e == "v": d.rectangle([c - w / 2, a, c + w / 2, b], fill=col)
        else: d.rectangle([a, c - w / 2, b, c + w / 2], fill=col)
    for n, a, b in canteiros: d.rectangle([0, a, 1268, b], fill=(0, 200, 0, 110))
    for n, x0, x1, y0, y1, f, s in torres:
        d.rectangle([x0, y0, x1, y1], outline=(0, 80, 255, 255), width=3); d.text((x0 + 3, y0 + 3), n.split("_")[0], fill=(0, 0, 255, 255))
    Image.alpha_composite(im, ov).convert("RGB").save(os.path.join(aqui, "planta_sobreposta.png"))
except Exception as ex:
    print("sem overlay", ex)
