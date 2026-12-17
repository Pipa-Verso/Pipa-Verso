# 28/10/2026: pipas da imagem 1 (deltas de nylon estampados e os 3 deltas "prisma"). Contorno traçado à mão na grade 0..10 da
# caixa de cada pipa (x da esquerda, z de baixo, como nas folhas de análise). As estampas são desenho NOSSO com a mesma
# composição, cores e posição dos elementos da referência (leão, tigre, águia... não são copiados da foto do vendedor).
# desenhar(p, lado) → (referência recortada, máscara da vela, cor) no mesmo quadro de pixels.
import numpy as np, math, os
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as nd

AQUI = os.path.dirname(os.path.abspath(__file__))
exec(open(AQUI + "/caixas.py", encoding="utf-8").read())
CX = {n: (f, x0, y0, x1, y1) for f, l in CAIXAS.items() for n, x0, y0, x1, y1 in l}

def espelho(dir_):
    """Metade direita (do bico para baixo, terminando no eixo x=5) → contorno inteiro."""
    esq = [(10 - x, z) for x, z in reversed(dir_[1:-1])]
    return dir_ + esq

def catmull(pts, cantos=(), n=10):
    """Suaviza o contorno fechado; pontos em 'cantos' (índices) ficam vivos (bico, pontas das asas)."""
    out = []; N = len(pts)
    for i in range(N):
        p0, p1, p2, p3 = (np.array(pts[(i + k) % N], float) for k in (-1, 0, 1, 2))
        if i in cantos or (i + 1) % N in cantos:
            for t in np.linspace(0, 1, n, endpoint=False): out.append(tuple(p1 + (p2 - p1) * t))
            continue
        for t in np.linspace(0, 1, n, endpoint=False):
            t2, t3 = t * t, t * t * t
            out.append(tuple(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3)))
    return out

CONT = {
 "Leao":     (espelho([(5, 9.95), (10, 4.05), (9.2, 4.45), (8.2, 4.85), (7.2, 5.05), (6.3, 4.95), (5.6, 4.6), (5, 4.3)]), (0, 1)),
 "Cachorro": (espelho([(5, 9.95), (10, 3.5), (9.2, 3.95), (8.2, 4.55), (7.2, 4.85), (6.4, 4.75), (6.0, 4.2), (5.6, 3.5), (5, 3.2)]), (0, 1)),
 "Tubarao":  (espelho([(5, 9.95), (10, 3.55), (9.0, 4.25), (8.0, 4.75), (7.2, 4.85), (6.7, 4.45), (6.95, 3.25), (6.1, 3.85), (5.4, 3.85), (5, 3.9)]), (0, 1, 6)),
 "Aguia":    (espelho([(5, 9.95), (10, 2.95), (9, 3.5), (8, 3.95), (7, 4.2), (6.1, 4.1), (5.5, 3.7), (5, 3.4)]), (0, 1)),
 "Sorriso":  (espelho([(5, 9.9), (10, 5.9), (9.3, 5.95), (8.6, 6.25), (8.0, 6.6), (7.6, 6.75), (5, 5.0)]), (0, 1, 5, 6)),
 "Sereia":   (espelho([(5, 9.95), (10, 5.05), (5.75, 5.05), (5.6, 4.0), (5.4, 3.0), (5.3, 2.2), (5.5, 1.2), (5.7, 0.15), (5, 0.3)]), (0, 1, 2, 7)),
 "Tigre":    (espelho([(5, 9.95), (10, 3.2), (9, 3.8), (8, 4.3), (7, 4.6), (6.1, 4.45), (5.5, 4.0), (5, 3.6)]), (0, 1)),
 "Cobra":    ([(5, 9.95), (9.9, 5.05), (5.75, 5.05), (5.6, 4.0), (5.55, 2.4), (5.3, 1.2), (4.6, 0.6), (3.8, 0.8), (3.3, 1.8), (3.1, 3.4), (2.95, 4.2),
               (2.75, 4.0), (2.5, 2.6), (2.2, 1.0), (1.95, 0.05), (2.05, 0.1), (2.4, 1.2), (2.65, 2.4), (2.85, 3.2), (3.0, 2.8), (3.15, 1.6), (3.6, 0.3),
               (4.5, 0.0), (5.0, 0.4), (4.85, 1.3), (4.5, 2.4), (4.4, 4.0), (4.25, 5.05), (0.1, 5.05)], (0, 1, 2, 14, 28)),
}
PRISMA = espelho([(5, 10), (10, 0.7), (8.5, 1.4), (7.5, 2.1), (6.7, 2.5), (6.0, 2.0), (5.5, 0.6), (5, 0.0)])
CONT.update({n: (PRISMA, (0, 1, 7, 13)) for n in ("Delta_verde", "Delta_azul", "Delta_vermelho")})
ASPECTO_PRISMA = 1.80 / 0.95

def rgb(*c): return tuple(int(v * 255) for v in c)

class Tela:
    def __init__(self, W, H, ss=2):
        self.W, self.H, self.ss = W, H, ss
        self.im = Image.new("RGB", (W * ss, H * ss), (128, 128, 128)); self.d = ImageDraw.Draw(self.im)
    def P(self, x, z): return (x / 10 * self.W * self.ss, (1 - z / 10) * self.H * self.ss)
    def poli(self, pts, cor, contorno=None, larg=0):
        self.d.polygon([self.P(*p) for p in pts], fill=rgb(*cor), outline=rgb(*contorno) if contorno else None, width=int(larg * self.ss) if larg else 1)
    def elipse(self, cx, cz, rx, rz, cor, contorno=None, larg=0):
        a, b = self.P(cx - rx, cz + rz), self.P(cx + rx, cz - rz)
        self.d.ellipse([a, b], fill=rgb(*cor) if cor else None, outline=rgb(*contorno) if contorno else None, width=max(1, int(larg * self.ss)))
    def linha(self, pts, cor, larg):
        self.d.line([self.P(*p) for p in pts], fill=rgb(*cor), width=max(1, int(larg * self.W * self.ss)), joint="curve")
    def arco_pts(self, cx, cz, rx, rz, a0, a1, n=40):
        return [(cx + rx * math.cos(math.radians(a)), cz + rz * math.sin(math.radians(a))) for a in np.linspace(a0, a1, n)]
    def final(self): return np.asarray(self.im.resize((self.W, self.H), Image.LANCZOS)).astype(np.float32) / 255

def gradiente(W, H, cores_z):
    """Gradiente vertical: lista (z 0..10, cor)."""
    z = (1 - (np.arange(H) + 0.5) / H) * 10
    zs = [a for a, _ in cores_z]; out = np.zeros((H, 3), np.float32)
    for k in range(3): out[:, k] = np.interp(z, zs, [c[k] for _, c in cores_z])
    return np.broadcast_to(out[:, None, :], (H, W, 3)).copy()

def colar(base, tela_img, mascara_desenho):
    return np.where(mascara_desenho[..., None], tela_img, base)

# ------------------------------------------------------------------ estampas
PRETO, BRANCO, OURO, OURO2 = (0.05, 0.05, 0.06), (0.96, 0.96, 0.94), (0.96, 0.74, 0.12), (0.85, 0.55, 0.06)
VERM, VERM2 = (0.86, 0.10, 0.10), (0.65, 0.05, 0.08)

def juba(t, cx, cz, rx, rz, cor1, cor2, n=46, sem=1):
    r = np.random.default_rng(sem)
    pts = []
    for k in range(n):
        a = 2 * math.pi * k / n; f = 1.0 + 0.18 * r.random() * (k % 2)
        pts.append((cx + rx * f * math.cos(a), cz + rz * f * math.sin(a)))
    t.poli(pts, cor1)
    for k in range(n * 2):                                     # mechas: traços do meio para fora
        a = 2 * math.pi * k / (n * 2) + r.uniform(-0.05, 0.05); f0, f1 = 0.35, 0.95 + 0.15 * r.random()
        t.linha([(cx + rx * f0 * math.cos(a), cz + rz * f0 * math.sin(a)), (cx + rx * f1 * math.cos(a + 0.08), cz + rz * f1 * math.sin(a + 0.08))], cor2, 0.004)

def pata(t, cx, cz, lado, cor, unha):
    t.elipse(cx, cz, 0.75, 0.55, cor, PRETO, 0.002 * t.W)
    for k in range(4):
        x = cx + lado * (-0.5 + 0.33 * k) ; z = cz + 0.35 + 0.08 * (k % 2)
        t.elipse(x, z, 0.16, 0.22, cor, PRETO, 0.0015 * t.W)
        t.poli([(x - 0.06, z + 0.15), (x + 0.06, z + 0.15), (x + lado * 0.12, z + 0.5)], unha)

def boca_aberta(t, cx, cz, w, h, dentes=6):
    t.elipse(cx, cz, w, h, VERM2, PRETO, 0.006 * t.W)
    t.elipse(cx, cz - h * 0.25, w * 0.6, h * 0.45, (0.95, 0.35, 0.45))   # língua
    for s in (-1, 1):                                                  # presas
        t.poli([(cx + s * w * 0.55, cz + h * 0.85), (cx + s * w * 0.35, cz + h * 0.85), (cx + s * w * 0.45, cz - h * 0.1)], BRANCO)
        t.poli([(cx + s * w * 0.55, cz - h * 0.85), (cx + s * w * 0.35, cz - h * 0.85), (cx + s * w * 0.45, cz + h * 0.05)], BRANCO)

def olho(t, cx, cz, r, iris, bravo=0):
    t.elipse(cx, cz, r * 1.25, r, (0.98, 0.95, 0.8), PRETO, 0.004 * t.W)
    t.elipse(cx, cz, r * 0.7, r * 0.8, iris); t.elipse(cx, cz, r * 0.3, r * 0.55, PRETO)
    t.elipse(cx - r * 0.25, cz + r * 0.3, r * 0.15, r * 0.15, BRANCO)
    if bravo: t.linha([(cx - r * 1.4 * bravo, cz + r * 1.4), (cx + r * 1.4 * bravo, cz + r * 0.7)], PRETO, 0.005)

def est_leao(t):
    t.poli([(0, 0), (10, 0), (10, 10), (0, 10)], PRETO)
    corpo = [(5, 9.6), (6.6, 8.6), (8.6, 6.4), (9.3, 4.7), (8.2, 4.95), (7.2, 5.15), (6.3, 5.05), (5.6, 4.7), (5, 4.4), (4.4, 4.7), (3.7, 5.05), (2.8, 5.15), (1.8, 4.95), (0.7, 4.7), (1.4, 6.4), (3.4, 8.6)]
    t.poli(catmull(corpo, (), 8), OURO2)
    juba(t, 5, 7.0, 2.3, 2.9, OURO, (0.72, 0.42, 0.04))
    t.elipse(5, 6.9, 1.15, 1.7, (0.98, 0.83, 0.35))                     # rosto
    t.elipse(5, 7.8, 0.75, 0.9, (0.99, 0.9, 0.6))
    olho(t, 4.45, 7.85, 0.18, (0.85, 0.6, 0.1)); olho(t, 5.55, 7.85, 0.18, (0.85, 0.6, 0.1))
    t.poli([(4.7, 7.25), (5.3, 7.25), (5, 6.9)], (0.35, 0.2, 0.15))     # nariz
    boca_aberta(t, 5, 6.15, 0.5, 0.55)
    pata(t, 2.3, 5.75, -1, OURO, (0.6, 0.6, 0.65)); pata(t, 7.7, 5.75, 1, OURO, (0.6, 0.6, 0.65))

def est_tigre(t):
    t.poli([(0, 0), (10, 0), (10, 10), (0, 10)], PRETO)
    for s in (-1, 1):                                                   # arabescos dourados dos lados
        for k, (rx, rz) in enumerate(((1.6, 1.0), (1.1, 0.7), (0.6, 0.4))):
            t.d.arc([t.P(5 + s * 2.6 - rx, 6.6 + rz), t.P(5 + s * 2.6 + rx, 6.6 - rz)], 0, 360, fill=rgb(*OURO), width=int(0.008 * t.W * t.ss))
        t.linha([(5 + s * 1.2, 5.3), (5 + s * 3.0, 5.0), (5 + s * 4.3, 4.6)], OURO, 0.006)
    face = [(5, 9.7), (6.1, 9.2), (6.6, 8.1), (6.5, 6.8), (5.9, 5.6), (5, 5.0), (4.1, 5.6), (3.5, 6.8), (3.4, 8.1), (3.9, 9.2)]
    t.poli(catmull(face, (), 8), (0.95, 0.58, 0.12))
    for k in range(7):                                                  # listras
        z = 9.3 - k * 0.5
        for s in (-1, 1):
            t.poli([(5 + s * 0.35, z), (5 + s * (1.6 - 0.05 * k), z - 0.15), (5 + s * (1.5 - 0.05 * k), z - 0.3)], PRETO)
    t.elipse(5, 6.4, 0.9, 0.8, BRANCO)
    olho(t, 4.4, 7.9, 0.2, (0.9, 0.75, 0.15), 1); olho(t, 5.6, 7.9, 0.2, (0.9, 0.75, 0.15), -1)
    t.poli([(4.7, 7.2), (5.3, 7.2), (5, 6.85)], (0.9, 0.45, 0.45))
    boca_aberta(t, 5, 6.0, 0.45, 0.45)

def est_aguia(t):
    g = gradiente(t.W * t.ss, t.H * t.ss, [(3, (0.92, 0.95, 0.98)), (6, (0.55, 0.78, 0.95)), (10, (0.35, 0.62, 0.9))])
    t.im = Image.fromarray((g * 255).astype(np.uint8)); t.d = ImageDraw.Draw(t.im)
    for s in (-1, 1):                                                   # asas de penas
        for k in range(9):
            x = 5 + s * (0.9 + 0.38 * k); t.poli([(x, 5.6 + 0.1 * k), (x + s * 0.5, 5.4 + 0.08 * k), (x + s * 0.25, 4.6 + 0.05 * k)], (0.78, 0.82, 0.9), (0.4, 0.45, 0.6), 0.002 * t.W)
        pata(t, 5 + s * 2.6, 5.9, s, (0.98, 0.82, 0.15), (0.15, 0.15, 0.15))
    cab = [(5, 9.6), (6.0, 9.2), (6.4, 8.0), (6.2, 6.4), (5.6, 5.4), (5, 5.0), (4.4, 5.4), (3.8, 6.4), (3.6, 8.0), (4.0, 9.2)]
    t.poli(catmull(cab, (), 8), BRANCO)
    r = np.random.default_rng(4)
    for k in range(60):
        x = r.uniform(3.9, 6.1); z = r.uniform(5.4, 9.1); t.linha([(x, z), (x + (x - 5) * 0.08, z - 0.35)], (0.55, 0.6, 0.72), 0.0015)
    olho(t, 4.45, 8.3, 0.17, (0.95, 0.55, 0.1), 1); olho(t, 5.55, 8.3, 0.17, (0.95, 0.55, 0.1), -1)
    t.poli([(4.5, 8.0), (5.5, 8.0), (5.45, 7.0), (5.05, 6.3), (4.6, 6.9)], (0.98, 0.78, 0.1), PRETO, 0.004 * t.W)   # bico
    t.poli([(4.75, 7.3), (5.25, 7.3), (5.05, 6.6)], (0.9, 0.35, 0.3))

def est_cachorro(t):
    t.poli([(0, 0), (10, 0), (10, 10), (0, 10)], (0.88, 0.12, 0.10))
    for s in (-1, 1):                                                   # faixa azul na borda de fuga
        t.poli([(5 + s * 1.0, 4.85), (5 + s * 2.2, 4.85), (5 + s * 3.2, 4.55), (5 + s * 4.2, 4.0), (5 + s * 5.2, 3.3), (5 + s * 5.2, 2.0), (5 + s * 1.0, 2.0)], (0.25, 0.62, 0.92))
    face = [(4.4, 10), (5.6, 10), (5.9, 8.6), (6.6, 7.2), (6.6, 5.4), (6.0, 4.2), (5, 3.2), (4.0, 4.2), (3.4, 5.4), (3.4, 7.2), (4.1, 8.6)]
    t.poli(catmull(face, (0, 1), 8), (0.98, 0.84, 0.15), PRETO, 0.004 * t.W)
    for s in (-1, 1):
        t.elipse(5 + s * 1.85, 7.0, 0.62, 0.62, BRANCO, PRETO, 0.006 * t.W); t.elipse(5 + s * 1.95, 7.0, 0.32, 0.36, PRETO); t.elipse(5 + s * 1.85, 7.15, 0.1, 0.1, BRANCO)
    t.elipse(5, 5.6, 1.15, 0.8, BRANCO, PRETO, 0.004 * t.W)
    for x, z in ((4.3, 5.7), (4.6, 5.3), (5.4, 5.3), (5.7, 5.7), (4.4, 5.9), (5.6, 5.9)): t.elipse(x, z, 0.06, 0.06, PRETO)
    t.poli([(4.55, 6.9), (5.45, 6.9), (5.3, 6.3), (4.7, 6.3)], PRETO)
    t.elipse(5, 4.65, 0.3, 0.28, (0.9, 0.3, 0.35), PRETO, 0.003 * t.W)

def est_tubarao(t):
    t.poli([(0, 0), (10, 0), (10, 10), (0, 10)], (0.08, 0.28, 0.78))
    for s in (-1, 1):
        t.poli([(5 + s * 2.0, 4.95), (5 + s * 3.2, 4.85), (5 + s * 4.2, 4.5), (5 + s * 5.2, 3.6), (5 + s * 5.2, 2), (5 + s * 2.0, 2)], PRETO)
    cab = [(5, 9.3), (6.4, 9.0), (7.1, 8.0), (7.0, 6.2), (6.4, 4.8), (5, 4.2), (3.6, 4.8), (3.0, 6.2), (2.9, 8.0), (3.6, 9.0)]
    t.poli(catmull(cab, (), 8), (0.98, 0.86, 0.12), (0.2, 0.7, 0.9), 0.006 * t.W)
    t.poli(catmull([(5, 8.95), (6.05, 8.7), (6.6, 7.9), (6.5, 6.3), (5.9, 5.0), (5, 4.6), (4.1, 5.0), (3.5, 6.3), (3.4, 7.9), (3.95, 8.7)], (), 8), (0.1, 0.3, 0.8))
    boca = catmull([(3.4, 7.2), (6.6, 7.2), (6.3, 5.6), (5, 4.9), (3.7, 5.6)], (0, 1), 8)
    t.poli(boca, (0.85, 0.08, 0.08), PRETO, 0.005 * t.W)
    for k in range(7):                                                   # dentes
        x = 3.75 + k * 0.42; t.poli([(x, 7.15), (x + 0.36, 7.15), (x + 0.18, 6.6)], BRANCO)
        if 0 < k < 6: t.poli([(x, 5.25 - abs(k - 3) * 0.05), (x + 0.36, 5.25 - abs(k - 3) * 0.05), (x + 0.18, 5.75)], BRANCO)
    t.elipse(4.3, 8.2, 0.42, 0.3, BRANCO, PRETO, 0.004 * t.W); t.elipse(5.75, 8.2, 0.42, 0.3, BRANCO, PRETO, 0.004 * t.W)
    t.elipse(4.4, 8.15, 0.12, 0.14, PRETO); t.elipse(5.65, 8.15, 0.12, 0.14, PRETO)
    t.linha([(3.8, 8.7), (4.7, 8.35)], PRETO, 0.008); t.linha([(6.25, 8.7), (5.35, 8.35)], PRETO, 0.008)
    t.poli([(4.75, 8.3), (5.05, 9.1), (5.25, 7.4)], (0.85, 0.08, 0.08))   # nariz/barbatana vermelha
    for s in (-1, 1): t.poli([(5 + s * 0.8, 4.6), (5 + s * 1.95, 3.25), (5 + s * 1.2, 4.0)], (0.1, 0.3, 0.8))

def est_sorriso(t):
    t.poli([(0, 0), (10, 0), (10, 10), (0, 10)], (0.13, 0.12, 0.17))
    t.poli([(5, 9.9), (8.15, 7.45), (5, 5.0), (1.85, 7.45)], (0.99, 0.88, 0.05))
    t.poli([(5, 9.9), (5.6, 9.4), (4.9, 8.1), (4.6, 8.5)], (0.97, 0.96, 0.9))       # reforço branco
    for x in (4.05, 5.75): t.elipse(x, 8.45, 0.42, 0.5, PRETO); t.elipse(x - 0.12, 8.6, 0.13, 0.15, BRANCO)
    sorriso = t.arco_pts(5, 7.85, 2.0, 1.45, 195, 345)
    t.poli(sorriso + [(6.4, 7.35), (5, 6.95), (3.6, 7.35)], (0.2, 0.08, 0.08))
    t.poli(catmull([(4.0, 6.75), (5.2, 6.55), (5.7, 6.85), (5.5, 6.45), (4.6, 6.3)], (), 6), (0.96, 0.35, 0.15))
    t.linha(t.arco_pts(5, 7.85, 2.05, 1.5, 192, 348), PRETO, 0.022)
    for x0 in (2.95, 7.05): t.linha([(x0 - 0.25, 7.65), (x0 + 0.25, 7.25)], PRETO, 0.018)

def est_sereia(t):
    g = gradiente(t.W * t.ss, t.H * t.ss, [(0, (0.6, 0.78, 0.3)), (5.0, (0.95, 0.35, 0.55)), (6.5, (0.98, 0.75, 0.25)), (10, (0.98, 0.95, 0.35))])
    t.im = Image.fromarray((g * 255).astype(np.uint8)); t.d = ImageDraw.Draw(t.im)
    r = np.random.default_rng(9)
    for k in range(26):                                                  # bolhas
        x, z = r.uniform(1, 9), r.uniform(5.3, 9); rr = r.uniform(0.08, 0.22)
        if abs(x - 5) > 1.4: t.elipse(x, z, rr * 0.6, rr, (0.85, 0.95, 0.98), (0.4, 0.75, 0.85), 0.002 * t.W)
    for s in (-1, 1):                                                    # algas
        for k in range(3): t.linha([(5 + s * (2.6 + 0.6 * k), 5.1), (5 + s * (2.8 + 0.6 * k), 6.0), (5 + s * (2.5 + 0.6 * k), 6.8)], (0.25, 0.6, 0.25), 0.006)
    cabelo = [(5, 9.6), (6.1, 9.0), (6.4, 7.6), (6.6, 6.0), (6.9, 5.1), (5.9, 5.3), (5, 5.6), (4.1, 5.3), (3.1, 5.1), (3.4, 6.0), (3.6, 7.6), (3.9, 9.0)]
    t.poli(catmull(cabelo, (), 8), (0.95, 0.5, 0.12))
    for k in range(30):
        a = r.uniform(-1, 1); t.linha([(5 + a * 0.8, 9.2), (5 + a * 1.6, 7.0), (5 + a * 1.9, 5.3)], (0.8, 0.35, 0.08), 0.003)
    t.elipse(5, 7.9, 0.75, 0.95, (0.99, 0.87, 0.76))                     # rosto
    for x in (4.65, 5.35): t.elipse(x, 7.9, 0.2, 0.26, (0.2, 0.35, 0.8), PRETO, 0.003 * t.W); t.elipse(x - 0.05, 7.98, 0.07, 0.08, BRANCO)
    t.elipse(5, 7.25, 0.16, 0.08, (0.9, 0.35, 0.4))
    for k in range(7): t.elipse(4.3 + 0.23 * k, 6.75 - 0.15 * math.sin(k / 6 * math.pi), 0.1, 0.1, (0.95, 0.6, 0.7), (0.6, 0.3, 0.4), 0.002 * t.W)  # colar
    for k in range(6): t.elipse(4.3 + 0.28 * k, 9.45 + 0.1 * (k % 2), 0.16, 0.14, (0.98, 0.45, 0.55))          # flores
    t.elipse(5, 6.1, 0.55, 0.6, (0.99, 0.87, 0.76))
    t.linha([(3.4, 7.6), (4.4, 6.6)], (0.7, 0.3, 0.6), 0.005); t.poli([(3.2, 7.9), (3.55, 7.5), (3.3, 7.4), (3.0, 7.55)], (0.98, 0.9, 0.2))   # varinha
    # cauda: escamas
    for kz in range(28):
        z = 5.0 - kz * 0.18
        for kx in range(-4, 5):
            x = 5.05 + kx * 0.16 + (kz % 2) * 0.08
            c = (0.3, 0.75, 0.35) if (kx + kz) % 3 else (0.95, 0.55, 0.15)
            t.elipse(x, z, 0.1, 0.12, c, (0.15, 0.4, 0.2), 0.0015 * t.W)

def est_cobra(t):
    t.poli([(0, 0), (10, 0), (10, 10), (0, 10)], (0.95, 0.35, 0.75))
    t.poli([(5, 9.95), (7.6, 7.5), (6.2, 5.05), (3.8, 5.05), (2.4, 7.5)], (0.55, 0.85, 0.2))
    for s in (-1, 1):                                                    # cobrinhas dos lados
        t.linha([(5 + s * 3.2, 5.4), (5 + s * 3.7, 6.0), (5 + s * 3.2, 6.4), (5 + s * 3.7, 6.9)], (0.1, 0.5, 0.15), 0.012)
    capuz = [(5, 9.9), (6.3, 9.0), (7.0, 7.4), (6.4, 6.0), (5.6, 5.3), (5, 5.2), (4.4, 5.3), (3.6, 6.0), (3.0, 7.4), (3.7, 9.0)]
    t.poli(catmull(capuz, (), 8), (0.75, 0.9, 0.15), PRETO, 0.004 * t.W)
    for kz in range(14):                                                 # escamas pretas do capuz
        for kx in range(-6, 7):
            x, z = 5 + kx * 0.28 + (kz % 2) * 0.14, 5.6 + kz * 0.28
            if (x - 5) ** 2 / 3.6 + (z - 7.4) ** 2 / 4.5 < 1 and abs(x - 5) > 0.7: t.elipse(x, z, 0.1, 0.09, None, PRETO, 0.002 * t.W)
    t.poli(catmull([(5, 8.9), (5.8, 8.2), (5.7, 7.3), (5, 6.9), (4.3, 7.3), (4.2, 8.2)], (), 6), (0.88, 0.12, 0.12), PRETO, 0.004 * t.W)
    for s in (-1, 1): t.poli([(5 + s * 0.5, 8.3), (5 + s * 0.3, 8.3), (5 + s * 0.4, 7.4)], BRANCO); t.elipse(5 + s * 0.85, 9.0, 0.22, 0.16, (0.2, 0.75, 0.3), PRETO, 0.003 * t.W)
    # corpo: verde com faixas amarelas da barriga e borda escura
    for kz in range(40):
        z = 5.05 - kz * 0.13
        t.poli([(0, z), (10, z), (10, z - 0.13), (0, z - 0.13)], (0.97, 0.88, 0.2) if kz % 2 else (0.35, 0.68, 0.12))
        t.poli([(0, z), (10, z), (10, z - 0.02), (0, z - 0.02)], (0.15, 0.3, 0.08))

def est_prisma(t, nome):
    cores = {"Delta_verde": ([(0.85, 0.95, 0.15), (0.62, 0.88, 0.12), (0.35, 0.72, 0.1)], PRETO, None),
             "Delta_azul": ([(0.5, 0.8, 0.98), (0.3, 0.6, 0.96), (0.12, 0.38, 0.86)], (0.62, 0.88, 0.12), None),
             "Delta_vermelho": ([(0.99, 0.82, 0.84), (0.97, 0.52, 0.52), (0.88, 0.14, 0.18)], PRETO, (0.55, 0.88, 0.9))}[nome]
    return cores

ESTAMPAS = dict(Leao=est_leao, Tigre=est_tigre, Aguia=est_aguia, Cachorro=est_cachorro, Tubarao=est_tubarao, Sorriso=est_sorriso, Sereia=est_sereia, Cobra=est_cobra)

def desenhar(p, lado):
    nome = p["nome"]; f, x0, y0, x1, y1 = CX[nome]
    ref = np.asarray(Image.open(AQUI + "/refs/" + f).convert("RGB").crop((x0, y0, x1, y1))).astype(np.float32) / 255
    if nome.startswith("Delta_"):
        W, H = lado, int(lado / ASPECTO_PRISMA)
    else:
        a = (x1 - x0) / (y1 - y0); W, H = (lado, int(lado / a)) if a >= 1 else (int(lado * a), lado)
    pts, cantos = CONT[nome]
    cont = catmull(pts, cantos, 12)
    t = Tela(W, H)
    m_im = Image.new("L", (W * 2, H * 2), 0); ImageDraw.Draw(m_im).polygon([t.P(*q) for q in cont], fill=255)
    m = np.asarray(m_im.resize((W, H), Image.LANCZOS)) > 127
    if nome in ESTAMPAS:
        ESTAMPAS[nome](t); cor = t.final()
    else:
        faixas, borda, quilha = est_prisma(t, nome)
        # faixas paralelas à borda de fuga (distância até ela), preto no resto; vertical preta no meio
        fuga = Image.new("L", (W, H), 0); dr = ImageDraw.Draw(fuga)
        tr = [q for q in catmull(PRISMA, (0, 1, 7, 13), 12)]
        i0 = 12; tr = tr[i0:-i0 + 1] if False else tr
        sem_bordas = [q for q in tr if not (q[1] > 0.75 + (10 - 0.75) * (1 - abs(q[0] - 5) / 5) - 0.6)]
        dr.line([(q[0] / 10 * W, (1 - q[1] / 10) * H) for q in sem_bordas], fill=255, width=3)
        d = nd.distance_transform_edt(np.asarray(fuga) == 0) / W                     # em frações da largura
        cor = np.empty((H, W, 3), np.float32); cor[:] = PRETO
        lim = [0.035, 0.07, 0.115]
        for k in reversed(range(3)): cor[d < lim[k]] = faixas[k]
        xx = (np.arange(W)[None, :] + 0.5) / W * 10
        cor[np.broadcast_to(np.abs(xx - 5) < 0.18, (H, W))] = PRETO
        if quilha: cor[np.broadcast_to((np.abs(xx - 5) < 0.12), (H, W)) & (np.arange(H)[:, None] < H * 0.55) & (np.arange(H)[:, None] > H * 0.12)] = quilha
        # viés (borda costurada) colorido nas bordas de ataque
        dd = nd.distance_transform_edt(m) / W
        zz = (1 - (np.arange(H)[:, None] + 0.5) / H) * 10
        ataque = np.broadcast_to(zz > 0.75 + (10 - 0.75) * (1 - np.abs(xx - 5) / 5) - 0.9, (H, W))
        cor[(dd < 0.006) & ataque] = borda
    return ref, m, cor
