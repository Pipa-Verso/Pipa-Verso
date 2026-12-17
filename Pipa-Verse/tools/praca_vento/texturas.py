# Praça do Vento — texturas repetíveis (PIL) + recorte do campão da vista superior aprovada.
# Saída: cenarios/Mapa Relo City/Praça do vento/gerado/texturas/*.png
import os, json, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as ndi

PASTA = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.normpath(os.path.join(PASTA, "..", ".."))
GER = os.path.join(RAIZ, "cenarios", "Mapa Relo City", "Praça do vento", "gerado")
TEX = os.path.join(GER, "texturas"); os.makedirs(TEX, exist_ok=True)
rnd = random.Random(3); np.random.seed(3)

def ruido(n, escala, amp):
    r = np.random.rand(n // escala + 2, n // escala + 2)
    r = np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((n + escala * 2, n + escala * 2), Image.BICUBIC))[:n, :n] / 255.0
    return (r - 0.5) * 2 * amp

def salvar(arr, nome):
    Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).save(os.path.join(TEX, nome)); print(nome)

def tijolos(nome, n, cols, linhas, base_cores, junta, var=14, espinha=False):
    """piso de blocos (intertravado): fiadas desencontradas; cada bloco com cor sorteada."""
    img = Image.new("RGB", (n, n), junta); d = ImageDraw.Draw(img)
    bw, bh = n / cols, n / linhas
    for j in range(linhas):
        off = (bw / 2) * (j % 2)
        for i in range(-1, cols + 1):
            x0 = i * bw + off; y0 = j * bh
            c = rnd.choice(base_cores); c = tuple(max(0, min(255, v + rnd.randint(-var, var))) for v in c)
            for dx in (-n, 0, n):
                d.rectangle([x0 + 2 + dx, y0 + 2, x0 + bw - 2 + dx, y0 + bh - 2], fill=c)
    a = np.asarray(img).astype(float) + ruido(n, 8, 10)[..., None]
    salvar(a, nome)

# intertravado rosado/terracota (como a vista de cima): bloco 20 x 10 cm, textura = 2 m
tijolos("piso_intertravado.png", 1024, 10, 20, [(206, 150, 124), (196, 136, 112), (214, 166, 138), (188, 128, 104), (220, 176, 150)], (150, 112, 96))
# passeio do campão: placas de concreto creme 1 m, textura = 2 m
img = Image.new("RGB", (1024, 1024), (172, 160, 142)); d = ImageDraw.Draw(img)
for i in range(2):
    for j in range(2):
        c = tuple(v + rnd.randint(-8, 8) for v in (214, 202, 182))
        d.rectangle([i * 512 + 3, j * 512 + 3, i * 512 + 509, j * 512 + 509], fill=c)
salvar(np.asarray(img).astype(float) + ruido(1024, 16, 9)[..., None] + ruido(1024, 3, 5)[..., None], "passeio_concreto.png")
# calçada da rua: placas cinza 0,5 m, textura = 2 m
img = Image.new("RGB", (1024, 1024), (128, 124, 120)); d = ImageDraw.Draw(img)
for i in range(4):
    for j in range(4):
        c = tuple(v + rnd.randint(-10, 10) for v in (178, 174, 168))
        d.rectangle([i * 256 + 2, j * 256 + 2, i * 256 + 253, j * 256 + 253], fill=c)
salvar(np.asarray(img).astype(float) + ruido(1024, 12, 8)[..., None], "calcada_rua.png")
# asfalto (textura = 4 m)
a = np.full((1024, 1024, 3), (78, 77, 80), float) + ruido(1024, 4, 9)[..., None] + ruido(1024, 64, 7)[..., None]
salvar(a, "asfalto.png")
# grama dos canteiros (textura = 3 m)
g = np.zeros((1024, 1024, 3)); n1 = ruido(1024, 4, 1) ; n2 = ruido(1024, 48, 1)
g[..., 0] = 86 + 22 * n1 + 14 * n2; g[..., 1] = 128 + 28 * n1 + 18 * n2; g[..., 2] = 40 + 10 * n1
salvar(g, "grama_canteiro.png")
# concreto do skate (textura = 6 m), juntas de dilatação a cada 3 m
a = np.full((1024, 1024, 3), (190, 186, 180), float) + ruido(1024, 6, 6)[..., None] + ruido(1024, 96, 10)[..., None]
a[:, 509:515] -= 40; a[509:515, :] -= 40; a[:, :3] -= 40; a[:3, :] -= 40
salvar(a, "concreto_skate.png")
# telha cerâmica (textura = 1,2 m): 4 fiadas de capa-canal
img = Image.new("RGB", (512, 512), (150, 66, 34)); d = ImageDraw.Draw(img)
for j in range(4):
    for i in range(8):
        c = tuple(max(0, min(255, v + rnd.randint(-14, 14))) for v in (214, 102, 52))
        d.rounded_rectangle([i * 64 + 3, j * 128 + 4, i * 64 + 60, j * 128 + 122], 18, fill=c)
        d.line([i * 64 + 31, j * 128 + 10, i * 64 + 31, j * 128 + 118], fill=tuple(int(v * 1.1) for v in c), width=8)
salvar(np.asarray(img).astype(float) + ruido(512, 8, 6)[..., None], "telha.png")
# terra do canteiro
a = np.full((512, 512, 3), (104, 76, 50), float) + ruido(512, 3, 12)[..., None]
salvar(a, "terra.png")

# ---------- campão: recorte da vista superior (fora do polígono = vizinho mais próximo) ----------
P = json.load(open(os.path.join(GER, "planta.json"), encoding="utf-8"))
S = P["escala_m_por_px"]; OX, OY = P["origem_px"]
poly_px = [(x / S + OX, OY - y / S) for x, y in P["campao"]]
im = Image.open(os.path.join(GER, "html_0.png")).convert("RGB")
W, H = im.size
mc = Image.new("L", (W, H), 0); ImageDraw.Draw(mc).polygon(poly_px, fill=255)
camp = ndi.binary_erosion(np.asarray(mc) > 127, iterations=6)       # tira a borda (sombras, postes)
xs = [p[0] for p in poly_px]; ys = [p[1] for p in poly_px]
bx0, bx1, by0, by1 = int(min(xs)) - 2, int(max(xs)) + 3, int(min(ys)) - 2, int(max(ys)) + 3
a = np.asarray(im)[by0:by1, bx0:bx1].astype(float)
mk = camp[by0:by1, bx0:bx1]
# remove objetos escuros/claros pontuais (postes, sombras de árvore) dentro do campão
lum = a.mean(-1); med = ndi.median_filter(lum, size=15)
ruim = (np.abs(lum - med) > 38) | ~mk
idx = ndi.distance_transform_edt(ruim, return_distances=False, return_indices=True)
a = a[idx[0], idx[1]]
a = np.asarray(Image.fromarray(a.astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6))).astype(float)
L = 2048; Hh = int(L * (by1 - by0) / (bx1 - bx0))
img = Image.fromarray(a.astype(np.uint8)).resize((L, Hh), Image.LANCZOS)
# grão fino de grama por cima (a imagem tem ~0,22 m/px; o fino evita borrão visto do chão)
arr = np.asarray(img).astype(float) + ruido(L, 2, 9)[:Hh, :L, None] * np.array([0.8, 1.0, 0.5])
salvar(arr, "campao.png")
box = [round((bx0 - OX) * S, 3), round((OY - by1) * S, 3), round((bx1 - OX) * S, 3), round((OY - by0) * S, 3)]
json.dump({"campao_box": box}, open(os.path.join(TEX, "campao_box.json"), "w"))
print("campão box (m):", box)
