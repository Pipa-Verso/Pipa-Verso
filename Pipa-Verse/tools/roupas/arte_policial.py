# 29/10/2026 — arte própria do uniforme do policial (bordados), desenhada por nós a partir da foto de referência:
#   etiqueta "POLICE" do peito (fundo azul-marinho, borda e letras brancas bordadas)
#   escudo do boné: borda prata bordada, fundo preto, "POLICE" e águia dourada com escudinho listrado (desenho nosso).
# O escudo segue o MESMO contorno da malha (largura por altura de larg_escudo em a7.py), em coordenadas do objeto:
#   u = (x + 0.030) / 0.060 ; v = (z - 1.436) / 0.058.
import numpy as np, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter

SAI = r"D:/Pipa Verse/Pipa-Verse/Roupas/tex/arte"
os.makedirs(SAI, exist_ok=True)
FONTE = r"C:/Windows/Fonts/arialbd.ttf"
rng = np.random.default_rng(29)


def bordado(img, forca=18):
    """Textura de linha de bordado: riscos finos diagonais e ruído leve."""
    a = np.asarray(img).astype(np.float32)
    h, w = a.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    fio = (np.sin((xx + yy) * 0.9) * 0.5 + 0.5) * forca - forca / 2
    a[..., :3] += fio[..., None] + rng.normal(0, 4, (h, w, 1))
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def etiqueta():
    W, H = 1400, 440
    im = Image.new('RGB', (W, H), (14, 18, 34))
    d = ImageDraw.Draw(im)
    d.rectangle([28, 28, W - 29, H - 29], outline=(232, 232, 236), width=22)
    f = ImageFont.truetype(FONTE, 230)
    tx = "POLÍCIA"; bb = d.textbbox((0, 0), tx, font=f)
    d.text(((W - (bb[2] - bb[0])) / 2 - bb[0], (H - (bb[3] - bb[1])) / 2 - bb[1] + 10), tx, font=f, fill=(236, 236, 240))
    im = bordado(im, 22).filter(ImageFilter.GaussianBlur(0.8))
    im.save(SAI + "/etiqueta_police.png")


def larg_escudo(v):
    return 1.0 if v > 0.74 else max(0.04, (v / 0.74) ** 0.55)


def topo_escudo(u):
    """Altura do topo (v) em cada u: bico no meio, cantos 13% mais baixos (como o escudo da foto)."""
    return 1.0 - 0.13 * abs(2 * u - 1) ** 1.3


def contorno_escudo(n=80, enc=1.0, borda=0.0):
    """Pontos (u, v) do contorno, encolhido por 'enc' em volta do centro (para a borda bordada)."""
    pts = []
    for v in np.linspace(0, topo_escudo(0.0), n): pts.append((0.5 + 0.5 * larg_escudo(v), v))
    for u in np.linspace(1, 0, n): pts.append((u, topo_escudo(u)))
    for v in np.linspace(topo_escudo(0.0), 0, n): pts.append((0.5 - 0.5 * larg_escudo(v), v))
    cx, cy = 0.5, 0.5
    return [(cx + (u - cx) * enc, cy + (v - cy) * enc + borda) for u, v in pts]


def escudo():
    N = 1024
    im = Image.new('RGB', (N, N), (8, 10, 18))
    d = ImageDraw.Draw(im)
    def P(u, v): return (u * N, (1 - v) * N)
    # contorno do escudo no espaço da malha (mesma função de a7.py)
    contorno = [P(u, v) for u, v in contorno_escudo()]
    d.polygon(contorno, fill=(176, 178, 184))                                   # borda prata bordada
    cont2 = [P(u, v) for u, v in contorno_escudo(enc=0.88, borda=0.01)]
    d.polygon(cont2, fill=(52, 54, 60))                                         # fundo cinza-chumbo
    # POLICE no alto
    f = ImageFont.truetype(FONTE, 128); tx = "POLÍCIA"; bb = d.textbbox((0, 0), tx, font=f)
    d.text(((N - (bb[2] - bb[0])) / 2 - bb[0], N * 0.15 - bb[1]), tx, font=f, fill=(222, 222, 226))
    # águia dourada (desenho nosso): penas em leque nas duas asas, corpo, cauda em leque, cabeça de perfil com bico curvo
    ouro, ouro2, ouro3 = (214, 168, 52), (150, 104, 22), (246, 214, 120)
    cx, cy = N * 0.5, N * 0.62
    def pena(x, y, comp, larg, ang, cor, borda):
        a = np.radians(ang); dx, dy = np.cos(a), -np.sin(a); nx, ny = -dy, dx
        pts = []
        for s in np.linspace(0, 1, 14):
            r = larg * np.sin(np.pi * min(1.0, s * 1.15)) ** 0.7 * (1 - 0.35 * s)
            pts.append((x + dx * comp * s + nx * r, y + dy * comp * s + ny * r))
        for s in np.linspace(1, 0, 14):
            r = larg * np.sin(np.pi * min(1.0, s * 1.15)) ** 0.7 * (1 - 0.35 * s)
            pts.append((x + dx * comp * s - nx * r, y + dy * comp * s - ny * r))
        d.polygon(pts, fill=cor, outline=borda)
    for s in (1, -1):                                       # asas ERGUIDAS (águia "aberta" da foto)
        Sx, Sy = cx + s * 40, cy - 40; Tx, Ty = cx + s * 165, cy - 215
        ang_osso = np.degrees(np.arctan2(-(Ty - Sy), (Tx - Sx) * s))            # ~60° acima da horizontal
        d.polygon([(Sx, Sy - 10), (Tx - s * 8, Ty), (Tx + s * 10, Ty + 18), (Sx + s * 10, Sy + 30)], fill=ouro, outline=ouro2)
        for fileira, (comp0, comp1, larg, cor) in enumerate(((60, 140, 18, ouro), (44, 92, 20, ouro3), (30, 52, 18, ouro))):
            for k in range(10):
                f_ = k / 9
                x = Sx + (Tx - Sx) * f_; y = Sy + (Ty - Sy) * f_ + fileira * 5
                ang = ang_osso - 95 + 55 * f_ ** 1.4                             # penas para fora; na ponta apontam para cima
                pena(x, y, comp0 + (comp1 - comp0) * f_, larg, ang if s > 0 else 180 - ang, cor if k % 2 else (ouro3 if cor == ouro else ouro), ouro2)
    for k in range(5):                                      # cauda em leque
        pena(cx + (k - 2) * 13, cy + 100, 105, 18, -90 + (k - 2) * 13, ouro if k % 2 else ouro3, ouro2)
    d.ellipse([cx - 48, cy - 70, cx + 48, cy + 115], fill=ouro, outline=ouro2, width=5)             # corpo
    # cabeça de águia de perfil (virada para a esquerda): nuca, testa achatada, bico em gancho, olho e sobrancelha
    cab = [(cx + 26, cy - 60), (cx + 30, cy - 100), (cx + 12, cy - 128), (cx - 18, cy - 132), (cx - 40, cy - 120),
           (cx - 66, cy - 112), (cx - 80, cy - 100), (cx - 78, cy - 86), (cx - 64, cy - 92), (cx - 52, cy - 90),
           (cx - 40, cy - 80), (cx - 18, cy - 66)]
    d.polygon(cab, fill=ouro3, outline=ouro2)
    d.polygon([(cx - 52, cy - 112), (cx - 80, cy - 100), (cx - 78, cy - 84), (cx - 66, cy - 94), (cx - 50, cy - 94)], fill=(236, 186, 48), outline=ouro2)
    d.ellipse([cx - 32, cy - 116, cx - 19, cy - 103], fill=(25, 20, 10))
    d.line([(cx - 40, cy - 118), (cx - 14, cy - 122)], fill=ouro2, width=6)
    # garras: ramo (esquerda) e flechas (direita), dourados como na foto
    for k in range(5):
        a = np.radians(200 + k * 12); x0, y0 = cx - 70 - k * 14, cy + 70 + k * 10
        d.ellipse([x0 - 16, y0 - 7, x0 + 16, y0 + 7], fill=ouro3, outline=ouro2)
    d.line([(cx - 40, cy + 60), (cx - 140, cy + 125)], fill=ouro2, width=7)
    for k in range(3):
        d.line([(cx + 40, cy + 60 + k * 8), (cx + 150, cy + 120 + k * 12)], fill=ouro2, width=6)
        d.polygon([(cx + 150, cy + 112 + k * 12), (cx + 170, cy + 126 + k * 12), (cx + 146, cy + 130 + k * 12)], fill=ouro3)
    # escudinho no peito: topo azul, listras vermelhas e brancas
    ex0, ex1, ey0, ey1 = cx - 42, cx + 42, cy - 20, cy + 95
    esc = [(ex0, ey0), (ex1, ey0), (ex1, ey0 + 70), (cx, ey1), (ex0, ey0 + 70)]
    d.polygon(esc, fill=(240, 240, 240))
    for k in range(7):
        x = ex0 + 6 + k * 12
        if k % 2 == 0: d.rectangle([x, ey0 + 26, x + 11, ey1], fill=(190, 30, 40))
    d.polygon(esc, outline=(120, 90, 20), width=4)
    d.rectangle([ex0, ey0, ex1, ey0 + 26], fill=(28, 50, 140))
    # máscara: fora do escudo fica a cor do boné
    m = Image.new('L', (N, N), 0); ImageDraw.Draw(m).polygon(contorno, fill=255)
    fundo = Image.new('RGB', (N, N), (10, 13, 26))
    im = Image.composite(bordado(im, 16), fundo, m).filter(ImageFilter.GaussianBlur(0.7))
    im.save(SAI + "/escudo_police.png")


etiqueta(); escudo()
print("arte salva em", SAI)
