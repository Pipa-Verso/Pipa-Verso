"""P08 — simula o ChaoTerraGrama (Shaders/ChaoTerraGrama.shader) com as texturas reais, no ponto da foto do Eduardo.
Reproduz o frag linha a linha (escalas, giros, Fbm, máscara, mistura por altura, variação macro, palha) e o PBR do URP
(UniversalFragmentPBR: difuso Lambert + especular Cook-Torrance mínimo do URP + GI: SH ambiente e reflexo do céu com
EnvironmentBRDF/fresnel). Luz/ambiente da cena ReeloCity: sol (1, .788, .541) × 1,655; ambiente trilight do RenderSettings;
reflexo do céu ≈ cor da névoa/horizonte (0,737, 0,851, 0,961) × intensidade 1. Câmera da foto: ~45° para baixo.
Casos: A rugosidade lida certa · B rugosidade lida como 0 (canal R vazio) · C texturas não chegam (cor = branco padrão, rug = 1)
· D shader cai no URP/Lit (fallback): ladrilho Tiles139, lisura 0. Saída: cor média sRGB (0–255) e lisura média, ao sol e na sombra."""
import numpy as np, math, sys
from PIL import Image
T = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/'
def tex(p, srgb=True, gray=False):
    im = Image.open(T + p).convert('L' if gray else 'RGB'); a = np.asarray(im, np.float32) / 255.0
    if srgb: a = np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4)
    return a
def amostra(img, uv):  # bilinear com repetição
    h, w = img.shape[:2]; x = (uv[..., 0] % 1.0) * w - 0.5; y = (1 - (uv[..., 1] % 1.0)) * h - 0.5
    x0 = np.floor(x).astype(int); y0 = np.floor(y).astype(int); fx = x - x0; fy = y - y0
    x0 %= w; y0 %= h; x1 = (x0 + 1) % w; y1 = (y0 + 1) % h
    if img.ndim == 3: fx = fx[..., None]; fy = fy[..., None]
    return (img[y0, x0] * (1 - fx) + img[y0, x1] * fx) * (1 - fy) + (img[y1, x0] * (1 - fx) + img[y1, x1] * fx) * fy
def frac(v): return v - np.floor(v)
def hash2(p):
    p = frac(p * np.array([123.34, 456.21])); d = (p * (p + 45.32)).sum(-1, keepdims=True); p = p + d; return frac(p[..., 0] * p[..., 1])
def ruido(p):
    i = np.floor(p); f = p - i; u = f * f * (3 - 2 * f)
    a = hash2(i); b = hash2(i + [1, 0]); c = hash2(i + [0, 1]); d = hash2(i + [1, 1])
    return (a * (1 - u[..., 0]) + b * u[..., 0]) * (1 - u[..., 1]) + (c * (1 - u[..., 0]) + d * u[..., 0]) * u[..., 1]
def fbm(p): return ruido(p) * 0.55 + ruido(p * 2.03 + 17.1) * 0.30 + ruido(p * 4.11 + 3.7) * 0.15
def girar(p, a): s, c = math.sin(a), math.cos(a); return np.stack([c * p[..., 0] - s * p[..., 1], s * p[..., 0] + c * p[..., 1]], -1)
def sstep(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def lum(c): return c[..., 0] * 0.299 + c[..., 1] * 0.587 + c[..., 2] * 0.114
def lin2srgb(c): c = np.clip(c, 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055) * 255

ESC = (2.7, 9.1, 2.3, 7.9); RET = (-185, 205, 350, 240); CONTRASTE, GRAMABASE = 0.5, 0.42
tc, gc = tex('Vegetacao_G1/Texturas/G1_Terra_Cor.jpg'), tex('Vegetacao_G1/Texturas/G1_Grama_Cor.jpg')
tr, gr = tex('Vegetacao_G1/Texturas/G1_Terra_Rug.jpg', False, True), tex('Vegetacao_G1/Texturas/G1_Grama_Rug.jpg', False, True)
mk_img = tex('Vegetacao_G1/Texturas/G1_Mascara_LN.png', False)
tiles = tex('Texturas/u_Tiles139_2K-JPG_Color.jpg')

# área 20 x 20 m em volta do ponto da foto (−150; 318), passo 5 cm
xs = np.arange(-160, -140, 0.05); zs = np.arange(308, 328, 0.05); X, Z = np.meshgrid(xs, zs); xz = np.stack([X, Z], -1)
ut1 = xz / ESC[0]; ut2 = girar(xz, 0.61) / ESC[1] + 0.37; ug1 = girar(xz, 1.9) / ESC[2]; ug2 = girar(xz, -0.83) / ESC[3] + 0.71
e1 = sstep(0.30, 0.70, fbm(xz / 6.3)); e2 = sstep(0.30, 0.70, fbm(xz / 5.1 + 9.3))
at = amostra(tc, ut1) * (1 - e1[..., None]) + amostra(tc, ut2) * e1[..., None]
ag = amostra(gc, ug1) * (1 - e2[..., None]) + amostra(gc, ug2) * e2[..., None]
rt = amostra(tr, ut1) * (1 - e1) + amostra(tr, ut2) * e1; rg = amostra(gr, ug1) * (1 - e2) + amostra(gr, ug2) * e2
um = (xz - [RET[0], RET[1]]) / [RET[2], RET[3]]; mk = amostra(mk_img, um)
macro = fbm(xz / 21.0); wg = np.clip(GRAMABASE + (macro - 0.5) * 1.1 + mk[..., 0] * 1.10 - mk[..., 1] * 0.75, 0, 1)
k = sstep(0.38, 0.62, wg + (lum(ag) - lum(at)) * CONTRASTE)
alb = at * (1 - k[..., None]) + ag * k[..., None]
v1 = fbm(xz / 37.0 + 4.1); v2 = ruido(xz / 11.0 + 1.3)
alb = alb * (0.86 + 0.24 * v1)[..., None]
s = (np.clip((v2 - 0.45) * 1.6, 0, 1) * 0.6)[..., None]; alb = alb * (1 - s) + alb * [1.08, 1.02, 0.86] * s
s = (np.clip(mk[..., 0] * 1.2 - 0.25, 0, 1) * 0.55)[..., None]; alb = alb * (1 - s) + (lum(alb)[..., None] * [1.05, 0.92, 0.58] * 1.05) * s
rug = rt * (1 - k) + rg * k

SOL = np.array([1, .788, .541]) * 1.6552; L = np.array([0.35, 0.80, 0.25]); L /= np.linalg.norm(L)   # sol alto (~53°)
V = np.array([0, 0.707, -0.707]); N = np.array([0, 1.0, 0]); H = (L + V) / np.linalg.norm(L + V)
CEU, EQ, CHAO = np.array([.241, .329, .430]), np.array([.290, .281, .284]), np.array([.339, .232, .138])
AMB = CEU * 0.75 + EQ * 0.25          # SH avaliado na normal para cima (≈ céu, um pouco do equador)
REFLEXO = np.array([.737, .851, .961])  # céu perto do horizonte (o que um chão liso espelha olhando a 45°)
def pbr(albedo, liso, sombra):
    liso = np.clip(liso, 0, 1)[..., None]; pr = 1 - liso; r = np.maximum(pr * pr, 0.0078125); r2 = r * r
    dif = albedo * 0.96; spec = 0.04
    NoH = max(N @ H, 0); LoH = max(L @ H, 0); NoL = max(N @ L, 0); NoV = max(N @ V, 1e-4)
    d = NoH * NoH * (r2 - 1) + 1.00001; termo = r2 / ((d * d) * max(0.1, LoH * LoH) * (r * 4 + 2))
    direto = (dif + spec * termo) * SOL * NoL * (0 if sombra else 1)
    fres = (1 - NoV) ** 4; graz = np.clip(liso + 0.04, 0, 1); red = 1 / (r2 + 1)
    gi = AMB * dif + REFLEXO * red * (spec + (graz - spec) * fres)
    return direto + gi
def caso(nome, albedo, liso):
    sol = lin2srgb(pbr(albedo, liso, False)).reshape(-1, 3).mean(0); somb = lin2srgb(pbr(albedo, liso, True)).reshape(-1, 3).mean(0)
    print('%-44s lisura %.2f | ao sol RGB (%3.0f,%3.0f,%3.0f) | na sombra RGB (%3.0f,%3.0f,%3.0f)' % (nome, float(np.mean(liso)), *sol, *somb))
print('albedo médio (sRGB):', tuple(lin2srgb(alb).reshape(-1, 3).mean(0).round()), ' rugosidade média %.2f' % rug.mean())
caso('A  rugosidade lida certa (liso = 1-rug)', alb, 1 - rug)
caso('B  rugosidade lida como 0 (liso = 1)', alb, np.ones_like(rug))
caso('C  texturas não chegam (branco, rug 1)', np.ones_like(alb), np.zeros_like(rug))
caso('D  fallback URP/Lit (ladrilho, lisura 0)', np.broadcast_to(tiles.reshape(-1, 3).mean(0), alb.shape), np.zeros_like(rug))
print('FOTO do Eduardo: chão (183,197,213); sombra do jogador azul média')
