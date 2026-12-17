# 28/10/2026: as 49 pipas das 6 imagens de referência do Eduardo → forma + textura de cada uma (Python comum: PIL, numpy, scipy, skimage).
# Para cada pipa grava:
#   cenarios/pipa_realista/modelos_ref/tex/<nome>_cor.png e _rug.png  (textura da vela no quadro da própria pipa)
#   tools/historia/cap2/pipa/modelos_ref/forma/<nome>.json  (contorno em metros, varetas, linha, rabiolas/fitas, material)
# O Blender (montar.py) só lê os .json e monta.
#  "vetor"     (r4, r5): contorno e cores tirados direto da imagem (fundo branco), fitas finas removidas do contorno
#  "pentagono" (r2, r3, r6): pipa quadrada brasileira (retângulo + bico); os 5 cantos vêm da foto e a foto é desentortada
#  "manual"    (r1): contorno traçado à mão na grade da referência; estampa desenhada por arte_r1.py
# Coordenadas "grade": 0..10 na caixa da pipa (x da esquerda, z de baixo), como nas folhas de análise.
import numpy as np, json, math, os, sys
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as nd
from scipy.cluster.vq import kmeans2
from skimage import measure, transform

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = "D:/Pipa Verse/Pipa-Verse"
TEXP = RAIZ + "/cenarios/pipa_realista/modelos_ref/tex"
FORMA = AQUI + "/forma"
TEXB = RAIZ + "/Texturas gratuitas/_baixar/ambientcg"
os.makedirs(TEXP, exist_ok=True); os.makedirs(FORMA, exist_ok=True)
exec(open(AQUI + "/caixas.py", encoding="utf-8").read())
CX = {n: (f, x0, y0, x1, y1) for f, l in CAIXAS.items() for n, x0, y0, x1, y1 in l}

C = dict(verm=(0.85, 0.12, 0.10), lar=(0.95, 0.45, 0.10), amar=(0.97, 0.80, 0.12), verde=(0.45, 0.72, 0.15), vesc=(0.13, 0.55, 0.20),
         azul=(0.15, 0.62, 0.86), aesc=(0.10, 0.30, 0.80), roxo=(0.50, 0.20, 0.62), rosa=(0.95, 0.35, 0.70), teal=(0.05, 0.62, 0.62),
         preto=(0.06, 0.06, 0.07), branco=(0.95, 0.95, 0.95))
ARCO_IRIS = ["verm", "lar", "amar", "verde", "azul", "aesc", "roxo"]

# ------------------------------------------------------------------ tabela das 49 pipas
# larg: largura real (m). mat: nylon | seda | plastico. arm: armação. k: nº de cores. caudas: (tipo, gx, gz|None, compr, cores, extra)
P = {}
def pipa(nome, modo, larg, mat, arm, caudas=(), k=8, r=0.03, **kw): P[nome] = dict(nome=nome, modo=modo, larg=larg, mat=mat, arm=arm, caudas=list(caudas), k=k, r=r, **kw)
# --- r1 (manual: contorno à mão; estampa em arte_r1.py)
fita_r1 = lambda gx, gz, comp=1.3, w=0.075: ("fita", gx, gz, comp, ARCO_IRIS, dict(larg=w))
pipa("Leao", "manual", 1.40, "nylon", "delta", [fita_r1(5, 4.3)])
pipa("Cachorro", "manual", 1.40, "nylon", "delta", [fita_r1(5, 3.25)])
pipa("Tubarao", "manual", 1.40, "nylon", "delta", [fita_r1(5.15, 3.9)])
pipa("Aguia", "manual", 1.40, "nylon", "delta", [fita_r1(5, 3.4)])
pipa("Sorriso", "manual", 1.20, "nylon", "delta", [fita_r1(5, 5.0, 1.5, 0.11)])
pipa("Sereia", "manual", 1.30, "nylon", "delta")
pipa("Tigre", "manual", 1.40, "nylon", "delta", [fita_r1(5, 3.6)])
pipa("Cobra", "manual", 1.20, "nylon", "delta")
pipa("Delta_verde", "manual", 1.80, "nylon", "delta_prisma", [("tubo", 5, None, 2.6, ["amar", "preto"], dict(larg=0.035, faixa=0.06))])
pipa("Delta_azul", "manual", 1.80, "nylon", "delta_prisma", [("tubo", 5, None, 2.2, ["verde", "preto"], dict(larg=0.05, faixa=0.12))])
pipa("Delta_vermelho", "manual", 1.80, "nylon", "delta_prisma", [("tubo", 5, None, 2.4, ["lar", "amar", "verde", "azul", "rosa", "verm"], dict(larg=0.05, faixa=0.07))])
# --- r2 / r3 (pipas quadradas de seda, bambu)
for n in ("Raia_estrela_laranja", "Raia_raios_rosa", "Raia_faixas_azul"): pipa(n, "pentagono", 0.60, "seda", "pentagono", k=5)
P["Raia_estrela_laranja"]["k"] = 5; P["Raia_raios_rosa"]["k"] = 3; P["Raia_faixas_azul"]["k"] = 6
for n, k in (("Raia_chevron", 6), ("Raia_cruz_azul", 3), ("Raia_estrela_roxa", 4)): pipa(n, "pentagono", 0.60, "seda", "pentagono", k=k)
CANTOS_MAO = {  # TL, TR (lado de cima, onde a vertical passa), BR, bico, BL — na grade 0..10 da caixa
 "Raia_estrela_laranja": [(2.2, 9.8), (9.8, 6.5), (7.0, 0.55), (2.3, 0.0), (0.0, 4.1)],
 "Raia_raios_rosa": [(3.1, 10.0), (10.0, 6.1), (7.0, 0.4), (2.1, 0.0), (0.0, 4.4)],
 "Raia_faixas_azul": [(3.1, 10.0), (10.0, 5.9), (7.3, 0.6), (2.3, 0.0), (0.0, 4.5)],
 "Raia_chevron": [(0.0, 5.2), (7.0, 10.0), (10.0, 5.05), (8.5, 0.05), (3.3, 0.05)],
 "Raia_cruz_azul": [(0.0, 5.2), (7.0, 10.0), (10.0, 5.1), (9.0, 0.6), (4.0, 0.0)],
 "Raia_estrela_roxa": [(0.0, 5.5), (7.0, 10.0), (10.0, 4.6), (8.1, 0.0), (3.4, 0.1)],
}
for n, c in CANTOS_MAO.items(): P[n]["cantos"] = c
# 11/11/2026 (Eduardo, conferência com a foto r2/r3): a vareta vertical passa bem acima da seda — o triângulo aberto (linha da
# ponta da vareta aos dois cantos de cima) tem ~24 % da largura nas quadradas de seda (era 12 %: o topo saía pequeno)
for n in CANTOS_MAO: P[n]["ponta"] = 0.24
# 11/11/2026 (Eduardo: "coloca rabiola em todas"): as quadradas de seda ganham a rabiola de tiras de sacola, nas cores de cada uma
for n, cs in (("Raia_estrela_laranja", ["lar", "preto"]), ("Raia_raios_rosa", ["rosa", "preto"]), ("Raia_faixas_azul", ["azul", "branco"]),
              ("Raia_chevron", ["amar", "preto"]), ("Raia_cruz_azul", ["azul", "verde"]), ("Raia_estrela_roxa", ["roxo", "verde"])):
    P[n]["caudas"] = [("rabiola", 5, None, 2.2, cs, dict(tiras=40))]
# --- r6 (pipas quadradas de plástico, bambu, rabiola de sacola preta)
rab_preta = ("rabiola", 5, None, 2.2, ["preto"], dict(tiras=40))
for n, k in (("Plastico_rosa_preto", 2), ("Plastico_azul", 1), ("Plastico_amarelo_preto", 2), ("Plastico_verde_preto", 2), ("Plastico_rosa", 1),
             ("Plastico_amarelo", 1), ("Plastico_laranja", 1), ("Plastico_preto_laranja", 2), ("Plastico_azul_escuro", 1), ("Plastico_azul_laranja", 2)):
    pipa(n, "pentagono", 0.50, "plastico", "pentagono", [rab_preta], k=k)
# 11/11/2026: cantos medidos nos pixels da r6 (máscara da vela por caixa; a detecção automática pegava o retângulo alto demais e
# o bico curto: retângulo 75 % / bico 25 % — a foto tem 62 % / 38 %, altura 1,10 × a largura). Simétricos em volta do bico.
# Ponta da vareta acima da seda na r6: 16–18 % da largura (medido; caixas cortam o topo de algumas) → 0,19.
CANTOS_R6 = {  # TL, TR, BR, bico, BL na grade 0..10 da caixa
 "Plastico_rosa_preto": [(0.26, 8.07), (9.39, 8.07), (9.22, 3.2), (4.87, 0.13), (0.61, 3.2)],
 "Plastico_azul": [(0.17, 8.4), (9.42, 8.4), (9.17, 3.33), (4.75, 0.2), (0.42, 3.33)],
 "Plastico_amarelo_preto": [(0.16, 8.38), (9.76, 8.38), (9.35, 3.18), (5.0, 0.06), (0.4, 3.18)],
 "Plastico_verde_preto": [(0.68, 8.51), (9.55, 8.51), (9.32, 3.31), (5.19, 0.26), (0.98, 3.31)],
 "Plastico_rosa": [(1.09, 8.48), (9.92, 8.48), (9.75, 3.51), (5.59, 0.6), (1.51, 3.51)],
 "Plastico_amarelo": [(0.69, 8.68), (9.91, 8.68), (9.4, 3.77), (5.34, 0.99), (0.0, 3.77)],
 "Plastico_laranja": [(0.43, 8.54), (9.49, 8.54), (9.23, 3.77), (4.83, 0.86), (0.68, 3.77)],
 "Plastico_preto_laranja": [(0.49, 8.48), (8.17, 8.48), (7.82, 3.44), (4.23, 0.13), (0.63, 3.44)],
 "Plastico_azul_escuro": [(0.48, 8.59), (9.76, 8.59), (9.35, 3.4), (5.0, 0.13), (0.56, 3.4)],
 "Plastico_azul_laranja": [(0.85, 8.55), (9.45, 8.55), (9.13, 3.27), (5.0, 0.13), (0.31, 3.27)],   # TL na foto some no laranja claro: espelhado
}
for n, c in CANTOS_R6.items(): P[n]["cantos"] = c; P[n]["ponta"] = 0.19
# --- r4 (vetores: fitas finas com e sem laços)
ff = lambda gx, gz, comp, cores, lacos=(): ("fitas", gx, gz, comp, cores, dict(lacos=list(lacos)))
pipa("Arco_arco_iris", "vetor", 1.00, "nylon", "arco", [("franja", None, None, 0.12, ["lar", "verm", "azul", "verde", "verm", "azul", "lar", "verde", "verm", "azul", "verde", "verm"], dict(n=12)),
     ff(5, None, 0.55, ["azul", "verm"])], k=7)
pipa("Losango_chevron", "vetor", 0.62, "seda", "losango", [ff(0.2, 8.1, 0.32, ["vesc"]), ff(9.8, 8.1, 0.32, ["azul"]), ff(5, None, 0.95, ["lar", "verm"])], k=9, bolas=[(0.2, 8.1, "verm"), (9.8, 8.1, "verm"), (5, 4.4, "verm")])
pipa("Losango_quatro", "vetor", 0.66, "seda", "losango", [ff(0.4, 8.0, 0.28, ["azul", "lar"]), ff(9.8, 7.9, 0.28, ["verm", "lar"]), ff(5, None, 0.62, ["azul", "lar", "verde"])], k=9)
pipa("Cupula_roxa", "vetor", 0.80, "nylon", "arco", [ff(0.1, 7.1, 0.5, ["amar", "verm"]), ff(9.9, 7.1, 0.5, ["teal", "verm"]), ff(5, None, 0.7, ["verm"], ["lar", "teal", "amar"])], k=7)
pipa("Andorinha", "vetor", 1.20, "nylon", "passaro", k=8)
pipa("Losango_cauda", "vetor", 0.95, "nylon", "arco", [ff(0.7, None, 0.55, ["lar", "azul"], ["amar", "azul", "verde"]), ff(9.4, None, 0.55, ["verde", "lar"], ["rosa", "azul"]),
     ff(5, None, 0.75, ["lar", "rosa"], ["verde", "amar", "azul"])], k=10)
pipa("Borboleta", "vetor", 0.90, "nylon", "borboleta", [ff(3.3, None, 0.6, ["verm", "amar", "verde"]), ff(6.8, None, 0.6, ["azul", "amar", "verm"])], k=10)
pipa("Peixe_delta", "vetor", 1.00, "nylon", "delta", k=7)
pipa("Losango_listrado", "vetor", 0.60, "seda", "losango", [ff(0.4, 8.1, 0.3, ["amar", "verm"]), ff(9.7, 8.1, 0.3, ["amar", "verm"]), ff(5, 3.9, 0.8, ["verm", "amar"])], k=6,
     lacos=[(0.4, 8.1, "verm"), (9.7, 8.1, "verm"), (5, 3.9, "verm")])
pipa("Losango_arco_iris", "vetor", 0.55, "seda", "losango", [ff(5, None, 0.62, ["lar", "roxo", "lar"], ["verm", "azul", "lar", "verde", "verde"])], k=12)
pipa("Passaro", "vetor", 1.20, "nylon", "passaro", k=8)
pipa("Arco_xadrez", "vetor", 1.00, "nylon", "arco", [ff(0.15, None, 0.22, ["verm"]), ff(1.6, None, 0.2, ["azul"]), ff(8.3, None, 0.2, ["azul"]), ff(9.85, None, 0.22, ["verm"]),
     ff(5, None, 0.85, ["teal", "verm"])], k=10)
pipa("Peixe_redondo", "vetor", 1.00, "nylon", "peixe", [ff(5, None, 0.55, ["roxo", "roxo", "roxo"])], k=8)
pipa("Arco_verde", "vetor", 1.00, "nylon", "arco", [ff(0.2, None, 0.12, ["verm", "verm"]), ff(5, None, 0.12, ["verm", "verm"]), ff(9.8, None, 0.12, ["verm", "verm"])], k=7,
     bolas=[(0.25, None, "verde"), (5, None, "verde"), (9.75, None, "verde")])
# --- r5
pipa("Patang", "vetor", 0.50, "seda", "patang", k=3, r=0.02)
pipa("Delta_arco_iris", "vetor", 1.00, "nylon", "delta", [("biruta", 5, None, 0.55, ["verm", "amar", "verde", "azul", "aesc", "roxo"], dict(larg=0.05))], k=9)
pipa("Andorinha_arco_iris", "vetor", 1.10, "nylon", "passaro", k=14, r=0.02)
pipa("Borboleta_arco_iris", "vetor", 0.90, "nylon", "borboleta", [ff(2.95, None, 1.1, ["verm", "verde"]), ff(6.45, None, 1.1, ["lar", "azul"])], k=14, r=0.025)
pipa("Delta_cauda_longa", "vetor", 1.00, "nylon", "delta", [("fita", 5, None, 1.6, ARCO_IRIS + ["rosa"], dict(larg=0.09, listras=True))], k=12)
pipa("Losango_degrade", "vetor", 0.60, "nylon", "losango", [ff(5, None, 1.1, ["azul", "verde", "verm", "amar"])], k=12)
pipa("Libelula", "vetor", 1.10, "nylon", "libelula", k=14, r=0.02)
pipa("Delta_fitas", "vetor", 1.00, "nylon", "delta", [ff(0.1, None, 0.9, ["azul", "rosa"]), ff(5, None, 0.95, ["azul", "rosa", "azul", "rosa"]), ff(9.9, None, 0.9, ["rosa", "azul"])], k=6, r=0.04)
P["Delta_fitas"]["fundo"] = 0.95
# 11/11/2026 (Eduardo: "coloca rabiola em todas"): as personalizadas que não tinham cauda ganham rabiola de tiras de sacola
for n, cs in (("Andorinha", ["verm", "branco"]), ("Andorinha_arco_iris", ["azul", "amar"]), ("Cobra", ["verde", "amar"]), ("Libelula", ["azul", "verde"]),
              ("Passaro", ["lar", "branco"]), ("Patang", ["verm", "branco"]), ("Peixe_delta", ["azul", "lar"]), ("Sereia", ["roxo", "teal"])):
    P[n]["caudas"] = list(P[n]["caudas"]) + [("rabiola", 5, None, 2.0, cs, dict(tiras=36))]
ORDEM = list(P)

# ------------------------------------------------------------------ utilidades
def carregar(f): return np.asarray(Image.open(RAIZ + "/tools/historia/cap2/pipa/modelos_ref/refs/" + f).convert("RGB")).astype(np.float32) / 255
def fundo(a, lim=0.84):
    mx, mn = a.max(2), a.min(2); return (mn > lim) & (mx - mn < 0.10)
def abrir(m, r): e = nd.distance_transform_edt(m) > r; return nd.distance_transform_edt(~e) <= r
def dilatar(m, r): return nd.distance_transform_edt(~m) <= r
def cr2(a, b): return float(a[0] * b[1] - a[1] * b[0])
def disco(r):
    r = max(1, int(round(r))); y, x = np.ogrid[-r:r + 1, -r:r + 1]; return x * x + y * y <= r * r
def ruido(h, w, celula, oitavas=4, sem=0):
    r = np.random.default_rng(sem); tot = np.zeros((h, w), np.float32); amp, peso = 1.0, 0.0
    for o in range(oitavas):
        c = max(2, int(celula / 2 ** o)); g = r.random((h // c + 2, w // c + 2)).astype(np.float32)
        im = Image.fromarray((g * 255).astype(np.uint8)).resize((w + 2 * c, h + 2 * c), Image.BICUBIC)
        tot += amp * (np.asarray(im)[c:c + h, c:c + w].astype(np.float32) / 255.0); peso += amp; amp *= 0.5
    return tot / peso
def suave(t): t = np.clip(t, 0, 1); return t * t * (3 - 2 * t)
def gravar(nome, arr):
    Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8)).save(f"{TEXP}/{nome}.png")

def quantizar(img, mascara, k, sem=3, juntar_sombra=False, marca=False, brilho=False):
    """Cores chapadas: k-means nos pixels da vela; cada pixel vira a cor do grupo; filtro de maioria tira o serrilhado."""
    px = img[mascara]
    if len(px) > 60000: px = px[np.random.default_rng(sem).choice(len(px), 60000, replace=False)]
    np.random.seed(sem)
    cen, _ = kmeans2(px.astype(np.float64), k, minit="++", seed=sem, iter=30)
    cen = cen.astype(np.float32)
    if juntar_sombra:
        # vetores do r4: metade direita é a mesma cor mais escura (sombra desenhada). Vira a cor clara (a luz do 3D faz a sombra).
        for i in range(len(cen)):
            for j in range(len(cen)):
                a, b = cen[i], cen[j]
                if i == j or b.sum() <= a.sum(): continue
                cos = a @ b / (np.linalg.norm(a) * np.linalg.norm(b) + 1e-6); rel = a.sum() / b.sum()
                if cos > 0.993 and 0.72 < rel < 0.95 and b.max() - b.min() > 0.15: cen[i] = b
    d = ((img[..., None, :] - cen[None, None]) ** 2).sum(-1)
    lab = d.argmin(-1)
    cnt = np.bincount(lab[mascara], minlength=len(cen))
    if marca:
        # marca d'água (texto branco translúcido por cima): cor = outra cor clareada (c + a(1 - c)) → volta para a outra
        for i in range(len(cen)):
            for j in range(len(cen)):
                if i == j or cnt[i] > cnt[j]: continue
                b = cen[j]; a_ = np.clip(((cen[i] - b) * (1 - b)).sum() / (((1 - b) ** 2).sum() + 1e-6), 0, 1)
                if 0.05 < a_ < 0.7 and np.abs(b + a_ * (1 - b) - cen[i]).max() < 0.085 and cnt[i] < 0.5 * cnt[j]: cen[i] = cen[j]
    if brilho:
        # reflexo do plástico/seda (cinza claro sem cor) dentro de uma cor escura → cor escura
        sat = cen.max(1) - cen.min(1); val = cen.max(1)
        escuros = [j for j in range(len(cen)) if val[j] < 0.25]
        for i in range(len(cen)):
            if sat[i] < 0.12 and 0.12 < val[i] < 0.72 and escuros and i not in escuros: cen[i] = cen[min(escuros, key=lambda j: -cnt[j])]
    # filtro de maioria (bordas retas)
    votos = np.stack([nd.gaussian_filter((lab == i).astype(np.float32), 1.6) for i in range(len(cen))], -1)
    lab = votos.argmax(-1)
    return cen[lab], cen

def contorno_metros(mascara, px_m, origem):
    """Maior contorno da máscara → lista de (x, z) em metros, um ponto a cada ~4 mm."""
    cs = measure.find_contours(np.pad(mascara, 1).astype(np.float32), 0.5)
    c = max(cs, key=len) - 1                                     # (linha, coluna)
    c = measure.approximate_polygon(c, 0.6)
    pts = np.stack([(c[:, 1] - origem[0]) / px_m, (origem[1] - c[:, 0]) / px_m], 1)
    # reamostra a cada 4 mm
    seg = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]
    n = max(40, int(seg[-1] / 0.004)); s = np.linspace(0, seg[-1], n, endpoint=False)
    pts = np.stack([np.interp(s, seg, pts[:, 0]), np.interp(s, seg, pts[:, 1])], 1)
    area = 0.5 * np.sum(pts[:, 0] * np.roll(pts[:, 1], -1) - np.roll(pts[:, 0], -1) * pts[:, 1])
    if area < 0: pts = pts[::-1]                                  # sentido anti-horário (visto de frente)
    return pts

# ------------------------------------------------------------------ armação (varetas) a partir da máscara
class Quadro:
    """Máscara da vela em pixels + conversão para metros (x = 0 no eixo de simetria, z = 0 na ponta de baixo)."""
    def __init__(self, mascara, larg_m):
        ys, xs = np.nonzero(mascara)
        self.m = mascara; self.px_m = (xs.max() - xs.min() + 1) / larg_m
        self.ox = (xs.max() + xs.min()) / 2; self.oy = ys.max()
        self.dist = nd.distance_transform_edt(mascara) / self.px_m      # distância até a borda (m)
        self.h, self.w = mascara.shape
    def pm(self, x, z): return self.ox + x * self.px_m, self.oy - z * self.px_m
    def mp(self, c, l): return (c - self.ox) / self.px_m, (self.oy - l) / self.px_m
    def d(self, x, z):
        c, l = self.pm(x, z); c, l = int(round(c)), int(round(l))
        if not (0 <= c < self.w and 0 <= l < self.h): return -1
        return self.dist[l, c]
    def coluna(self, x):
        c = int(round(self.ox + x * self.px_m))
        if not 0 <= c < self.w: return np.array([], int)
        col = np.nonzero(self.m[:, c])[0]
        return col
    def linha(self, z):
        l = int(round(self.oy - z * self.px_m))
        if not 0 <= l < self.h: return np.array([], int)
        return np.nonzero(self.m[l, :])[0]
    def topo(self): ys, xs = np.nonzero(self.m); return (self.oy - ys.min()) / self.px_m
    def rente(self, a, b, folga, n=120):
        """Vareta junto da borda a→b: cada ponto entra na vela (para o lado do meio) até ficar a 'folga' da borda."""
        a, b = np.array(a, float), np.array(b, float); t = b - a; nrm = np.array([-t[1], t[0]]) / np.linalg.norm(t)
        cen = np.array([0.0, self.topo() * 0.45])
        if np.dot(cen - (a + b) / 2, nrm) < 0: nrm = -nrm
        pts = []
        for u in np.linspace(0.02, 0.985, n):
            p = a + t * u
            for k in range(80):
                if self.d(*p) >= folga: pts.append(list(p)); break
                p = p + nrm * 0.001
        return pts if len(pts) > 10 else None
    def corrida(self, a, b, folga=0.007, n=400):
        """Trecho da reta a→b que fica dentro da vela a ≥ folga da borda (o maior trecho contínuo)."""
        a, b = np.array(a), np.array(b); ts = np.linspace(0, 1, n)
        ok = np.array([self.d(*(a + (b - a) * t)) >= folga for t in ts])
        melhor, ini = (0, 0), None
        for i, v in enumerate(list(ok) + [False]):
            if v and ini is None: ini = i
            if not v and ini is not None:
                if i - ini > melhor[1] - melhor[0]: melhor = (ini, i - 1)
                ini = None
        if melhor[1] <= melhor[0]: return None
        return [list(a + (b - a) * ts[melhor[0]]), list(a + (b - a) * ts[melhor[1]])]

def extremos(q):
    ys, xs = np.nonzero(q.m)
    i_esq = xs.argmin(); i_dir = xs.argmax(); i_top = ys.argmin()
    esq = q.mp(xs[i_esq], ys[ys.size and np.nonzero(xs == xs.min())[0]].mean() if False else ys[np.nonzero(xs == xs.min())[0]].mean())
    dir_ = q.mp(xs.max(), ys[np.nonzero(xs == xs.max())[0]].mean())
    top = q.mp(xs[np.nonzero(ys == ys.min())[0]].mean(), ys.min())
    return esq, dir_, top

def armacao(q, tipo, mat):
    """Varetas: lista de dict(pts=[(x,z)...], tipo='bambu'|'fibra'|'manga'). Linhas: tensores fora da vela."""
    V, L = [], []
    bam = "bambu" if mat in ("seda", "plastico") else "fibra"
    topo = q.topo(); col = q.coluna(0.0)
    zt, zb = (q.oy - col.min()) / q.px_m, (q.oy - col.max()) / q.px_m
    esp = q.corrida((0, zb), (0, zt))
    def largura_em(z):
        l = q.linha(z); return (l.max() - l.min()) / q.px_m if len(l) else 0
    def cruz(z, arq=True):
        r = q.corrida((-2, z), (2, z))
        if r: V.append(dict(pts=r, tipo=bam, arco=0.045 * (abs(r[1][0] - r[0][0]) / 0.52) if arq and mat == "seda" else 0.0))
    if tipo in ("delta", "delta_prisma"):
        esq, dir_, top = extremos(q)
        for p in (esq, dir_):
            r = q.rente(top, p, 0.005)
            if r: V.append(dict(pts=r, tipo="manga" if mat == "nylon" else bam))
        if esp: V.append(dict(pts=esp, tipo=bam))
        # travessa: liga as duas bordas de ataque a 40 % da altura delas, por trás
        zc = top[1] + (esq[1] - top[1]) * 0.62
        r = q.corrida((-2, zc), (2, zc), folga=0.03)
        if r: V.append(dict(pts=r, tipo=bam, atras=True))
    elif tipo == "pentagono":
        if esp:
            pt = getattr(q, "ponta", 0.12)                                                   # 11/11: medida na foto (P[...]["ponta"])
            V.append(dict(pts=[esp[0], [0, topo + pt * q.largura_m]], tipo=bam))           # a vertical passa acima da seda
            L.append([[q.TL[0], q.TL[1]], [0, topo + pt * q.largura_m - 0.004], [q.TR[0], q.TR[1]]])
        cruz(topo - 0.010, arq=False); cruz(q.zb_ret, arq=False)
    elif tipo == "losango":
        if esp: V.append(dict(pts=esp, tipo=bam))
        ws = [(largura_em(z), z) for z in np.linspace(0.05, topo - 0.05, 200)]; cruz(max(ws)[1])
    elif tipo in ("arco", "patang"):
        # vareta curva acompanhando a borda de cima (de ponta a ponta), mais a vertical
        if esp: V.append(dict(pts=esp, tipo=bam))
        esq, dir_, top = extremos(q); pts = []
        for x in np.linspace(esq[0] + 0.012, dir_[0] - 0.012, 160):
            col = q.coluna(x)
            if not len(col): continue
            z = (q.oy - col.min()) / q.px_m
            for _ in range(60):
                if q.d(x, z) >= 0.008: break
                z -= 0.0015
            pts.append([x, z])
        V.append(dict(pts=pts, tipo=bam, curva=True))
        if tipo == "arco":
            ws = [(largura_em(z), z) for z in np.linspace(0.05, topo - 0.05, 200)]; cruz(max(ws)[1] - 0.02)
    elif tipo in ("passaro", "borboleta", "libelula", "peixe"):
        if esp: V.append(dict(pts=esp, tipo=bam))
        ws = [(largura_em(z), z) for z in np.linspace(0.03, topo - 0.03, 300)]
        ws.sort(reverse=True); zs = [ws[0][1]]
        if tipo in ("borboleta", "libelula", "peixe"):
            for w, z in ws:
                if abs(z - zs[0]) > 0.18 * topo and w > 0.45 * ws[0][0]: zs.append(z); break
        for z in zs: cruz(z, arq=False)
    return V, L

# ------------------------------------------------------------------ texturas (material sobre as cores chapadas)
GRAO = None
def acabamento(cor, mascara, q, mat, V, L, sem):
    """Cor final + rugosidade. nylon: ripstop + bainha costurada; seda: fibras, cola, sombra das varetas e da aba;
    plástico: leve nuvem + fita adesiva nas bordas."""
    global GRAO
    h, w = mascara.shape
    out = cor.copy()
    dist = nd.distance_transform_edt(mascara) / q.px_m                # m até a borda
    mancha = ruido(h, w, max(8, w // 6), 4, sem) - 0.5
    rug = np.full((h, w), 0.6, np.float32)
    # sombra das varetas atrás (a vela é fina, a vareta aparece um pouco)
    som = np.zeros((h, w), np.float32)
    if V:
        img = Image.new("L", (w, h), 0); dr = ImageDraw.Draw(img)
        for v in V:
            larg = {"bambu": 0.005, "fibra": 0.004, "manga": 0.008}[v["tipo"]] * q.px_m
            dr.line([q.pm(*p) for p in v["pts"]], fill=255, width=max(1, int(larg)))
        som = np.asarray(img.filter(ImageFilter.GaussianBlur(float(max(0.6, 0.0006 * q.px_m))))).astype(np.float32) / 255
    if mat == "seda":
        if GRAO is None:
            g = np.asarray(Image.open(f"{TEXB}/Paper006/Paper006_2K-JPG_Color.jpg").convert("L")).astype(np.float32) / 255
            GRAO = g - nd.gaussian_filter(g, 6)
        g = np.asarray(Image.fromarray(((GRAO + 0.5) * 255).clip(0, 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)).astype(np.float32) / 255 - 0.5
        out *= (1 + 0.10 * mancha + 1.1 * g)[..., None]
        out *= (1 - 0.16 * som)[..., None]
        aba = (dist < 0.014) & (dist > 0.0)
        out *= np.where(aba, 0.93, 1.0)[..., None]                    # aba dobrada por trás da linha
        out *= (1 - 0.30 * suave((0.0009 - dist) / 0.0006))[..., None]  # a linha da armação na borda
        cola = (ruido(h, w, max(6, w // 40), 3, sem + 3) > 0.7) & ((som > 0.05) | aba)
        out *= np.where(cola, 0.965, 1.0)[..., None]; rug[:] = 0.62 + 0.1 * mancha; rug[cola] = 0.55
    elif mat == "nylon":
        # ripstop: quadriculado de 5 mm (fio mais grosso), trama fina, bainha de 9 mm com costura dupla
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32) / q.px_m
        grade = np.maximum(suave(1 - np.abs(((xx / 0.005) % 1) - 0.5) * 2 - 0.86 + 0.1) * 0, 0)
        fio = (np.abs(((xx / 0.005) % 1) - 0.5) > 0.44) | (np.abs(((yy / 0.005) % 1) - 0.5) > 0.44)
        out *= (1 + 0.05 * mancha)[..., None] * np.where(fio, 0.955, 1.0)[..., None]
        bainha = dist < 0.009
        out *= np.where(bainha, 0.90, 1.0)[..., None]
        cost = (np.abs(dist - 0.003) < 0.0005) | (np.abs(dist - 0.0065) < 0.0005)
        tr = ((xx + yy) / 0.004 % 1) < 0.6                              # pontos da costura
        out = np.where((cost & tr)[..., None], out * 0.72, out)
        out *= (1 - 0.06 * som)[..., None]
        rug[:] = 0.5 + 0.06 * mancha; rug[bainha] = 0.62
    elif mat == "plastico":
        out *= (1 + 0.05 * mancha)[..., None]
        fita = dist < 0.016
        out = np.where(fita[..., None], out * 0.96 + 0.035, out)       # fita adesiva transparente na borda (por cima da linha)
        out *= (1 - 0.08 * som)[..., None]
        out *= (1 - 0.25 * suave((0.0009 - dist) / 0.0006))[..., None]
        rug[:] = 0.16 + 0.04 * mancha; rug[fita] = 0.26
    out[~mascara] = out[mascara].mean(0) if mascara.any() else 0.5
    return np.clip(out, 0, 1), rug

# ------------------------------------------------------------------ cada modo
LADO_TEX = 2048
def modo_vetor(p):
    f, x0, y0, x1, y1 = CX[p["nome"]]
    a = carregar(f)[y0:y1, x0:x1]
    s = LADO_TEX / max(a.shape[:2])
    big = np.asarray(Image.fromarray((a * 255).astype(np.uint8)).resize((int(a.shape[1] * s), int(a.shape[0] * s)), Image.LANCZOS)).astype(np.float32) / 255
    m = ~fundo(big, p.get("fundo", 0.84))
    m = nd.binary_fill_holes(nd.binary_closing(m, disco(3)))
    # tira as fitas finas: abertura (o que é mais fino que 2r some) e depois devolve o que fica perto do miolo
    r = p["r"] * min(m.shape)
    nucleo = abrir(m, r)
    lab, n = nd.label(nucleo)
    if n > 1:
        # a pipa = o pedaço maior perto do meio da caixa
        tams = nd.sum(nucleo, lab, range(1, n + 1)); nucleo = lab == (1 + int(np.argmax(tams)))
    m = m & dilatar(nucleo, r * 1.5)
    lab, n = nd.label(m)
    if n > 1: tams = nd.sum(m, lab, range(1, n + 1)); m = lab == (1 + int(np.argmax(tams)))
    m = nd.binary_fill_holes(m)
    cor, cen = quantizar(big, m, p["k"] + (4 if f == "r4.jpg" else 0), juntar_sombra=(f == "r4.jpg"), marca=(f == "r4.jpg"))
    return big, m, cor

def modo_pentagono(p):
    f, x0, y0, x1, y1 = CX[p["nome"]]
    a = carregar(f)[y0:y1, x0:x1]
    s = 3.0
    big = np.asarray(Image.fromarray((a * 255).astype(np.uint8)).resize((int(a.shape[1] * s), int(a.shape[0] * s)), Image.LANCZOS)).astype(np.float32) / 255
    m0 = ~fundo(big)
    m = abrir(nd.binary_fill_holes(nd.binary_closing(m0, disco(4))), 0.02 * min(m0.shape))
    lab, n = nd.label(m)
    if n > 1: tams = nd.sum(m, lab, range(1, n + 1)); m = lab == (1 + int(np.argmax(tams)))
    # contorno convexo → 5 cantos (tira o canto de menor área até sobrar 5)
    c = measure.find_contours(np.pad(m, 1).astype(np.float32), 0.5); c = max(c, key=len) - 1
    from scipy.spatial import ConvexHull
    h = ConvexHull(c[:, ::-1]); vs = [c[i, ::-1] for i in h.vertices]          # (x, y) na imagem
    while len(vs) > 5:
        areas = [abs(cr2(vs[i] - vs[i - 1], vs[(i + 1) % len(vs)] - vs[i - 1])) for i in range(len(vs))]
        vs.pop(int(np.argmin(areas)))
    vs = np.array(vs)
    if cr2(vs[1] - vs[0], vs[2] - vs[0]) < 0: vs = vs[::-1]               # sentido horário na tela (y para baixo)
    # lado de cima = o que tem a vareta e a linha do lado de fora
    cont = []
    for i in range(5):
        a_, b_ = vs[i], vs[(i + 1) % 5]; t = b_ - a_; nrm = np.array([t[1], -t[0]]) / np.linalg.norm(t)
        cen = vs.mean(0)
        if np.dot((a_ + b_) / 2 - cen, nrm) < 0: nrm = -nrm
        k = 0
        for u in np.linspace(0.15, 0.85, 40):
            for d in np.linspace(0.03, 0.14, 12):
                q_ = a_ + t * u + nrm * d * np.linalg.norm(t)
                xi, yi = int(q_[0]), int(q_[1])
                if 0 <= yi < m0.shape[0] and 0 <= xi < m0.shape[1] and m0[yi, xi] and not m[yi, xi]: k += 1
        cont.append(k)
    i = int(np.argmax(cont))
    TL, TR, BR, TIP, BL = [vs[(i + j) % 5] for j in range(5)]
    if "cantos" in p:
        hh_, ww_ = big.shape[:2]
        TL, TR, BR, TIP, BL = [np.array([gx / 10 * ww_, (1 - gz / 10) * hh_]) for gx, gz in p["cantos"]]
    W = (np.linalg.norm(TR - TL) + np.linalg.norm(BR - BL)) / 2
    S = (np.linalg.norm(BR - TR) + np.linalg.norm(BL - TL)) / 2
    D = np.linalg.norm(TIP - (BL + BR) / 2)
    larg = p["larg"]; ppm = 1600 / larg                                         # px por metro na textura
    Hs, Ds = S / W * larg, D / W * larg
    mar = 0.02
    Wt, Ht = int((larg + 2 * mar) * ppm), int((Hs + Ds + 2 * mar) * ppm)
    def cpx(x, z): return ((x + larg / 2 + mar) * ppm, (Hs + Ds + mar - z) * ppm)
    can = {"TL": (-larg / 2, Hs + Ds), "TR": (larg / 2, Hs + Ds), "BR": (larg / 2, Ds), "TIP": (0, 0), "BL": (-larg / 2, Ds)}
    src = np.array([cpx(*can[k]) for k in ("TL", "TR", "BR", "TIP", "BL")]); dst = np.array([TL, TR, BR, TIP, BL])
    tf = transform.ProjectiveTransform(); tf.estimate(src, dst)
    warped = transform.warp(big, tf, output_shape=(Ht, Wt), order=1, mode="edge").astype(np.float32)
    img = Image.new("L", (Wt, Ht), 0); ImageDraw.Draw(img).polygon([tuple(x) for x in src], fill=255)
    mc = np.asarray(img) > 127
    lisa = nd.median_filter(warped, size=(9, 9, 1))
    if p["k"] == 1:
        cor0 = np.median(lisa[mc], axis=0); cor = np.broadcast_to(cor0, warped.shape).copy()
    else:
        cor, _ = quantizar(lisa, mc, p["k"] + (1 if p["mat"] == "plastico" else 0), brilho=True)
    p["_pent"] = dict(can=can, Hs=Hs, Ds=Ds)
    return warped, mc, cor

def modo_manual(p):
    import arte_r1
    return arte_r1.desenhar(p, LADO_TEX)

# ------------------------------------------------------------------ principal
def processar(nome):
    p = P[nome]
    if p["modo"] == "vetor": ref, m, cor = modo_vetor(p)
    elif p["modo"] == "pentagono": ref, m, cor = modo_pentagono(p)
    else: ref, m, cor = modo_manual(p)
    q = Quadro(m, p["larg"]); q.largura_m = p["larg"]
    if p["modo"] == "pentagono":
        c = p["_pent"]["can"]; q.TL, q.TR = c["TL"], c["TR"]; q.zb_ret = c["BR"][1] + 0.006; q.ponta = p.get("ponta", 0.12)
    V, L = armacao(q, p["arm"], p["mat"])
    final, rug = acabamento(cor, m, q, p["mat"], V, L, hash(nome) % 1000)
    gravar(nome + "_cor", final); gravar(nome + "_rug", np.repeat(rug[..., None], 3, 2))
    contorno = contorno_metros(m, q.px_m, (q.ox, q.oy))
    # conversão grade (0..10 da caixa) → metros
    hh, ww = m.shape
    def grade(gx, gz):
        if p["modo"] == "pentagono": return [0.0, 0.0]
        c_ = gx / 10 * ww; l_ = (1 - (gz if gz is not None else 0) / 10) * hh
        x = (c_ - q.ox) / q.px_m
        if gz is None:                                                  # na borda de baixo da vela, nessa coluna
            col = q.coluna(x)
            if not len(col):
                xs = [xx for xx in np.linspace(x - 2, x + 2, 801) if len(q.coluna(xx))]; x = min(xs, key=lambda xx: abs(xx - x)); col = q.coluna(x)
            return [x, (q.oy - col.max()) / q.px_m + 0.004]
        return [x, (q.oy - l_) / q.px_m]
    caudas = []
    for tipo, gx, gz, comp, cores, extra in p["caudas"]:
        if tipo == "franja":
            n = extra["n"]; xs = np.linspace(-p["larg"] / 2 * 0.96, p["larg"] / 2 * 0.96, n)
            for j, x in enumerate(xs):
                col = q.coluna(x)
                if len(col): caudas.append(dict(tipo="fitas", em=[x, (q.oy - col.max()) / q.px_m + 0.004], comp=comp, cores=[cores[j % len(cores)]], lacos=[]))
            continue
        em = [0.0, 0.004] if gx is None else grade(gx, gz)
        if tipo in ("tubo", "rabiola", "biruta") and gz is None and p["modo"] != "pentagono": em = grade(5 if gx is None else gx, None)
        caudas.append(dict(tipo=tipo, em=em, comp=comp, cores=cores, **extra))
    extras = dict(bolas=[[*grade(gx, gz), c] for gx, gz, c in p.get("bolas", [])], lacos=[[*grade(gx, gz), c] for gx, gz, c in p.get("lacos", [])])
    if p["modo"] == "pentagono": extras["pent"] = {k: list(v) for k, v in p["_pent"]["can"].items()}
    ys, xs = np.nonzero(m)
    uv = dict(x0=(0 - q.ox) / q.px_m, z0=(q.oy - hh) / q.px_m, sx=ww / q.px_m, sz=hh / q.px_m)   # x,z (m) → u = (x - x0)/sx, v = (z - z0)/sz
    dados = dict(nome=nome, ref=CX[nome][0], material=p["mat"], armacao=p["arm"], largura=p["larg"], altura=float((ys.max() - ys.min()) / q.px_m),
                 contorno=[[round(float(a), 5), round(float(b), 5)] for a, b in contorno], uv=uv,
                 varetas=[dict(v, pts=[[round(float(a), 5), round(float(b), 5)] for a, b in v["pts"]]) for v in V],
                 linhas=[[[round(float(a), 5), round(float(b), 5)] for a, b in l] for l in L], caudas=caudas, cores=C, **extras,
                 tex=f"{TEXP}/{nome}_cor.png", tex_rug=f"{TEXP}/{nome}_rug.png")
    json.dump(dados, open(f"{FORMA}/{nome}.json", "w", encoding="utf-8"), ensure_ascii=False, indent=0, default=float)
    # comparação para conferir: referência | textura final
    a = Image.fromarray((ref * 255).astype(np.uint8)).resize((400, int(400 * ref.shape[0] / ref.shape[1])))
    b = Image.fromarray((final * m[..., None] * 255 + (~m[..., None]) * 255).astype(np.uint8)).resize(a.size)
    cmp_ = Image.new("RGB", (820, a.size[1]), "white"); cmp_.paste(a, (0, 0)); cmp_.paste(b, (420, 0))
    ImageDraw.Draw(cmp_).text((4, 4), nome, fill=(255, 0, 0))
    os.makedirs(AQUI + "/analise/cmp", exist_ok=True); cmp_.save(f"{AQUI}/analise/cmp/{ORDEM.index(nome):02d}_{nome}.png")
    print(nome, "ok", len(contorno), "pts", len(V), "varetas", len(caudas), "caudas", f"{dados['altura']:.2f} m de altura")

if __name__ == "__main__":
    sys.path.insert(0, AQUI)
    alvo = sys.argv[1:] or ORDEM
    for n in alvo:
        try: processar(n)
        except Exception as e:
            import traceback; traceback.print_exc(); print("FALHOU", n)
