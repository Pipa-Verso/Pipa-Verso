"""Gera as fotografias das equipes e as placas do Hall da Fama (Python normal, antes do gerar_hall.py)."""
import os, random
TEXDIR = r"D:\Pipa Verse\Pipa-Verse\cenarios\hall\texturas"
os.makedirs(TEXDIR, exist_ok=True)
random.seed(11)


# ------------------------------------------------------------------ fotografias das equipes (imagens geradas)
def foto_equipe(arq, ano, cor_bandeira, n, semente):
    """Fotografia desbotada: crianças numa laje segurando a bandeira da equipe (silhuetas estilizadas, sem pessoas reais)."""
    from PIL import Image, ImageDraw
    r = random.Random(semente)
    W, H = 600, 420
    im = Image.new("RGB", (W, H), (int(150 + 40 * r.random()), int(180 + 30 * r.random()), 215))
    d = ImageDraw.Draw(im)
    d.rectangle((0, 250, W, H), fill=(170, 150, 130))                     # laje
    d.rectangle((0, 235, W, 255), fill=(120, 110, 100))
    for k in range(r.randint(2, 4)):                                     # pipas no céu
        x, y = r.randint(40, W - 40), r.randint(20, 120); s = r.randint(12, 22)
        d.polygon([(x, y - s), (x + s * 0.7, y), (x, y + s), (x - s * 0.7, y)], fill=tuple(r.randint(60, 240) for _ in range(3)))
    larg = W / (n + 1)
    for i in range(n):                                                   # crianças (silhuetas)
        cx = int(larg * (i + 1)); alt = r.randint(110, 140)
        pele = r.choice([(110, 75, 55), (150, 105, 75), (190, 145, 110), (80, 55, 40)])
        roupa = tuple(r.randint(40, 220) for _ in range(3))
        d.ellipse((cx - 16, 250 - alt - 34, cx + 16, 250 - alt - 2), fill=pele)
        d.rectangle((cx - 20, 250 - alt, cx + 20, 250 - alt + 70), fill=roupa)
        d.rectangle((cx - 16, 250 - alt + 70, cx - 3, 252), fill=(50, 55, 70)); d.rectangle((cx + 3, 250 - alt + 70, cx + 16, 252), fill=(50, 55, 70))
    bx = int(larg * (n // 2 + 0.5))                                      # bandeira
    d.rectangle((bx - 4, 60, bx + 2, 245), fill=(90, 70, 50))
    d.rectangle((bx + 2, 60, bx + 130, 140), fill=cor_bandeira)
    # desbotado + sépia nas mais antigas
    idade = max(0.0, min(1.0, (2026 - ano) / 30))
    sep = Image.new("RGB", (W, H), (200, 170, 120))
    im = Image.blend(im, sep, 0.15 + 0.35 * idade)
    im = Image.blend(im, Image.new("RGB", (W, H), (240, 235, 225)), 0.12 * idade)
    caminho = os.path.join(TEXDIR, arq); im.save(caminho); return caminho


def placa_img(arq, linhas, cor_fundo=(40, 35, 30), cor_txt=(235, 200, 110)):
    from PIL import Image, ImageDraw, ImageFont
    W, H = 800, 220
    im = Image.new("RGB", (W, H), cor_fundo); d = ImageDraw.Draw(im)
    fonte = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Fontes\LilitaOne-Regular.ttf"
    try:
        f1 = ImageFont.truetype(fonte, 70); f2 = ImageFont.truetype(fonte, 42)
    except Exception:
        f1 = f2 = ImageFont.load_default()
    d.rectangle((8, 8, W - 9, H - 9), outline=cor_txt, width=5)
    d.text((W / 2, 80), linhas[0], font=f1, fill=cor_txt, anchor="mm")
    if len(linhas) > 1:
        d.text((W / 2, 160), linhas[1], font=f2, fill=(220, 215, 205), anchor="mm")
    caminho = os.path.join(TEXDIR, arq); im.save(caminho); return caminho



campeoes = [("Os Ventania", 1998, (0.9, 0.2, 0.2)), ("Linha Fina da Vila", 2003, (0.95, 0.8, 0.15)), ("Céu de Lata", 2007, (0.2, 0.5, 0.9)),
            ("Rabiola Brava", 2011, (0.3, 0.75, 0.35)), ("Linha de Frente", 2019, (0.12, 0.12, 0.15)), ("Linha de Frente", 2021, (0.12, 0.12, 0.15)),
            ("Linha de Frente", 2023, (0.12, 0.12, 0.15))]
for i, (nome, ano, cor) in enumerate(campeoes):
    foto_equipe(f"foto_{i}.png", ano, tuple(int(c * 255) for c in cor), random.randint(4, 6), i + 3)
    placa_img(f"placa_{i}.png", [nome, f"Campeão do Grande Rélo · {ano}"])
placa_img("placa_reservada.png", ["Próximo campeão", "Grande Rélo de Reelo City"], (70, 50, 20))
print("imagens ok", sorted(os.listdir(TEXDIR)))
