"""Pipa do peito do Otávio desenhada pela FRENTE do corpo 3D (10/12/2026).

O UV do peito esquerdo é torto e tem costura perto do ombro: desenhar direto na
textura deformava a pipa. Aqui cada texel das faces da frente recebe a posição 3D
(x = horizontal, y = altura do OBJ exportado com modificadores) e a pipa é testada
nesse plano, em metros, com antisserrilhado pelo tamanho do texel.

Medidas tiradas da ficha (img0/ref_pipa), relativas à largura do tronco da camiseta Ws:
  altura do losango 0,214·Ws; centro 0,264·Ws para o peito ESQUERDO (+x) e 0,27·Ws
  abaixo do ponto mais baixo da gola na frente.
Uso: python pipa_projecao.py camiseta.obj textura_entrada.png saida.png
"""
import sys
import numpy as np
from PIL import Image
from collections import Counter

OBJ, SRC, DST = sys.argv[1:4]
AZUL = np.array([37, 56, 155.])
CREME = np.array([236, 224, 190.])
ESCURO = np.array([22, 32, 96.])
APAGAR = (640, 760, 885, 905)  # pipa anterior na textura (y0, x0... em linhas/colunas: ver abaixo)

# forma normalizada pela altura (x para o peito esquerdo, y para baixo), medida em ref_pipa.png
TOPO, ESQ, DIR, BAIXO = (0.056, -0.5), (-0.415, -0.141), (0.415, 0.064), (-0.056, 0.5)
RABIOLA = [(192, 300), (185, 318), (165, 335), (175, 352), (150, 372), (140, 390), (130, 410)]
RABIOLA = [((x - 211) / 195, (y - 192.5) / 195) for x, y in RABIOLA]

V, VT, F = [], [], []
for ln in open(OBJ):
    p = ln.split()
    if not p:
        continue
    if p[0] == 'v':
        V.append([float(x) for x in p[1:4]])
    elif p[0] == 'vt':
        VT.append([float(x) for x in p[1:3]])
    elif p[0] == 'f':
        F.append([(int(q.split('/')[0]) - 1, int(q.split('/')[1]) - 1) for q in p[1:]])
V, VT = np.array(V), np.array(VT)

cx_corpo = (V[:, 0].min() + V[:, 0].max()) / 2
X = V[:, 0] - cx_corpo
# largura do tronco = largura na barra (na ficha a camiseta cai reta: barra = peito)
ytop = V[:, 1].max()
faixa = V[:, 1] < V[:, 1].min() + 0.02
Ws = X[faixa].max() - X[faixa].min()
# gola: arestas de borda no alto, ponto mais baixo perto do centro e na frente
ec = Counter()
for f in F:
    vi = [a for a, b in f]
    for k in range(len(vi)):
        ec[tuple(sorted((vi[k], vi[(k + 1) % len(vi)])))] += 1
bv = {i for e, c in ec.items() if c == 1 for i in e}
bv = np.array(sorted(i for i in bv if V[i, 1] > ytop - 0.08 and abs(X[i]) < 0.03 and V[i, 2] > 0))
y_gola = V[bv, 1].min()
h = 0.214 * Ws
cx = 0.264 * Ws
cy = y_gola - 0.27 * Ws
print(f'Ws={Ws:.4f} m  altura pipa={h*1000:.1f} mm  centro x={cx*1000:.1f} mm  y_gola={y_gola:.4f}  cy={cy:.4f}')


def para_corpo(u, v):
    """forma normalizada -> (x, y) do OBJ."""
    return (cx + u * h, cy - v * h)


poly = np.array([para_corpo(*q) for q in (TOPO, DIR, BAIXO, ESQ)])
rab = np.array([para_corpo(*q) for q in RABIOLA])


def dist_seg(px, py, a, b):
    ax, ay = a
    bx, by = b
    dx, dy = bx - ax, by - ay
    t = np.clip(((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy), 0, 1)
    return np.hypot(px - ax - t * dx, py - ay - t * dy)


def dentro_poly(px, py, P):
    s = np.zeros(px.shape, bool)
    n = len(P)
    for i in range(n):
        x1, y1 = P[i]
        x2, y2 = P[(i + 1) % n]
        c = ((y1 > py) != (y2 > py)) & (px < (x2 - x1) * (py - y1) / (y2 - y1 + 1e-12) + x1)
        s ^= c
    return s


im = np.array(Image.open(SRC).convert('RGBA')).astype(float)
H, W = im.shape[:2]
im[APAGAR[1]:APAGAR[3], APAGAR[0]:APAGAR[2], :3] = AZUL  # apaga a pipa anterior

px_map = np.full((H, W), np.nan)
py_map = np.full((H, W), np.nan)
for f in F:
    vi = [a for a, b in f]
    P = V[vi]
    nrm = np.cross(P[1] - P[0], P[2] - P[0])
    if nrm[2] <= 0.25 * np.linalg.norm(nrm):
        continue  # só faces voltadas para a frente
    xs, ys = P[:, 0] - cx_corpo, P[:, 1]
    if xs.max() < cx - 1.2 * h or xs.min() > cx + 1.2 * h or ys.max() < cy - 1.6 * h or ys.min() > cy + 1.2 * h:
        continue
    for k in range(1, len(f) - 1):
        t = (f[0], f[k], f[k + 1])
        uv = np.array([VT[b] for a, b in t])
        q = np.array([[V[a, 0] - cx_corpo, V[a, 1]] for a, b in t])
        tx = uv[:, 0] * W - 0.5
        ty = (1 - uv[:, 1]) * H - 0.5
        x0, x1 = max(int(np.floor(tx.min())), 0), min(int(np.ceil(tx.max())), W - 1)
        y0, y1 = max(int(np.floor(ty.min())), 0), min(int(np.ceil(ty.max())), H - 1)
        if x1 < x0 or y1 < y0:
            continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        den = (ty[1] - ty[2]) * (tx[0] - tx[2]) + (tx[2] - tx[1]) * (ty[0] - ty[2])
        if abs(den) < 1e-12:
            continue
        l0 = ((ty[1] - ty[2]) * (gx - tx[2]) + (tx[2] - tx[1]) * (gy - ty[2])) / den
        l1 = ((ty[2] - ty[0]) * (gx - tx[2]) + (tx[0] - tx[2]) * (gy - ty[2])) / den
        l2 = 1 - l0 - l1
        sx = px_map[y0:y1 + 1, x0:x1 + 1]
        sy = py_map[y0:y1 + 1, x0:x1 + 1]
        # dentro do triângulo sempre; a folga de borda só preenche texel ainda vazio
        m = ((l0 >= 0) & (l1 >= 0) & (l2 >= 0)) | (
            (l0 >= -0.03) & (l1 >= -0.03) & (l2 >= -0.03) & np.isnan(sx))
        sx[m] = (l0 * q[0, 0] + l1 * q[1, 0] + l2 * q[2, 0])[m]
        sy[m] = (l0 * q[0, 1] + l1 * q[1, 1] + l2 * q[2, 1])[m]

ok = ~np.isnan(px_map)
# suaviza o mapa texel->corpo (convolução normalizada): sem isso a diagonal de cada
# quad (UV x 3D não coplanares) dobra as bordas retas da pipa
from scipy.ndimage import gaussian_filter
SIG = 4.0
peso = gaussian_filter(ok.astype(float), SIG)
for mp in (px_map, py_map):
    sm = gaussian_filter(np.where(ok, mp, 0.0), SIG) / np.maximum(peso, 1e-6)
    mp[ok] = sm[ok]
ys_, xs_ = np.where(ok)
pxv, pyv = px_map[ok], py_map[ok]
# tamanho do texel em metros (gradiente local)
gxm = np.gradient(np.where(ok, px_map, 0))
gym = np.gradient(np.where(ok, py_map, 0))
tex = np.hypot(np.hypot(gxm[0], gxm[1]), np.hypot(gym[0], gym[1]))[ok]
tex = np.clip(tex, 1e-5, 0.002)

# distância assinada ao losango (negativa dentro)
dpoly = np.min([dist_seg(pxv, pyv, poly[i], poly[(i + 1) % 4]) for i in range(4)], axis=0)
dentro = dentro_poly(pxv, pyv, poly)
sd = np.where(dentro, -dpoly, dpoly)
a_creme = np.clip(0.5 - sd / tex, 0, 1)
# varetas (vertical topo-baixo e travessa esq-dir) e contorno, no azul escuro
lv = h * 0.022
d_var = np.minimum(dist_seg(pxv, pyv, poly[0], poly[2]), dist_seg(pxv, pyv, poly[3], poly[1]))
a_var = np.clip(0.5 - (d_var - lv) / tex, 0, 1) * a_creme
a_cont = np.clip(0.5 - (np.abs(sd) - h * 0.012) / tex, 0, 1)
# rabiola creme ondulada
d_rab = np.min([dist_seg(pxv, pyv, rab[i], rab[i + 1]) for i in range(len(rab) - 1)], axis=0)
a_rab = np.clip(0.5 - (d_rab - h * 0.028) / tex, 0, 1)

cor = im[ys_, xs_, :3]
cor = cor * (1 - a_creme[:, None]) + CREME * a_creme[:, None]
cor = cor * (1 - a_var[:, None]) + AZUL * a_var[:, None]
cor = cor * (1 - a_cont[:, None]) + ESCURO * a_cont[:, None]
cor = cor * (1 - a_rab[:, None]) + CREME * a_rab[:, None]
im[ys_, xs_, :3] = cor
Image.fromarray(im.clip(0, 255).astype(np.uint8)).save(DST)
print('texels pintados:', int((a_creme > 0.01).sum() + (a_rab > 0.01).sum()))
