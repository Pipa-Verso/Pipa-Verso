"""Faixa lateral da bermuda do Otávio v2 (10/12/2026).

Reprovador: a faixa sumia de costas (estava deslocada para a frente), faltava o filete
escuro dos dois lados da faixa e o pesponto da barra (ficha img0/img1/img5).
Cada texel recebe por interpolação exata no triângulo:
  arc = arco (m) em volta da perna a partir do lado de fora (0 = costura lateral)
  alt = altura (m) acima da barra.
Antisserrilhado pela derivada de cada grandeza por texel no próprio triângulo.

Uso: python faixa_bermuda_v2.py bermuda.obj textura_in.png saida.png [larg_m] [desloc_m] [medir]
"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage

OBJ, SRC, DST = sys.argv[1:4]
LARG = float(sys.argv[4]) if len(sys.argv) > 4 else 0.022
OFF = float(sys.argv[5]) if len(sys.argv) > 5 else 0.0
MEDIR = 'medir' in sys.argv
GRAF = np.array([74, 74, 76.])
AMAR = np.array([224, 160, 32.])
FILETE = np.array([40, 42, 48.])      # debrum escuro dos dois lados da faixa (ficha)
PESP = np.array([112, 112, 116.])       # linha de pesponto (mais clara que o grafite)
FIL_L = 0.0018                        # largura de cada filete (m)
PESPONTOS = (0.0075, 0.0105)          # alturas das 2 linhas de pesponto acima da barra (m)
PESP_L = 0.0009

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
cx = (V[:, 0].min() + V[:, 0].max()) / 2
lado = np.sign(V[:, 0] - cx)
arc = np.zeros(len(V))
radial = np.zeros((len(V), 3))
alt = np.zeros(len(V))
for s in (-1, 1):
    m = lado == s
    P = V[m]
    ys = np.round(P[:, 1] / 0.01)
    yc, xc, zc = [], [], []
    for y in np.unique(ys):
        Q = P[ys == y]
        if len(Q) < 6:
            continue
        yc.append(Q[:, 1].mean())
        xc.append((np.percentile(Q[:, 0], 2) + np.percentile(Q[:, 0], 98)) / 2)
        zc.append((np.percentile(Q[:, 2], 2) + np.percentile(Q[:, 2], 98)) / 2)
    px_, pz_ = np.polyfit(yc, xc, 3), np.polyfit(yc, zc, 3)
    dx = s * (P[:, 0] - np.polyval(px_, P[:, 1]))
    dz = P[:, 2] - np.polyval(pz_, P[:, 1])
    r = np.hypot(dx, dz)
    # só a metade de FORA da perna tem arco válido; dentro (gancho/entreperna) = longe da faixa
    arc[m] = np.where(dx > 0, r * np.arctan2(dz, dx), 9.0)
    radial[m] = np.stack([s * dx / np.maximum(r, 1e-6), np.zeros_like(r), dz / np.maximum(r, 1e-6)], 1)
    alt[m] = P[:, 1] - P[:, 1].min()

im = np.array(Image.open(SRC).convert('RGBA')).astype(float)
H, W = im.shape[:2]
amap = np.full((H, W), np.nan)
hmap = np.full((H, W), np.nan)
pa = np.full((H, W), np.nan)
ph = np.full((H, W), np.nan)
for f in F:
    for k in range(1, len(f) - 1):
        t = (f[0], f[k], f[k + 1])
        vi = [a for a, b in t]
        aa = arc[vi].copy()
        if aa.max() - aa.min() > 0.08:
            aa[:] = 9.0  # costura de trás / metade de dentro: sem faixa, mas a barra continua
        nf = np.cross(V[vi[1]] - V[vi[0]], V[vi[2]] - V[vi[0]])
        if np.dot(nf, radial[vi].mean(0)) <= 0:
            continue  # face de dentro
        hh = alt[vi]
        uv = np.array([VT[b] for a, b in t])
        px = uv[:, 0] * W - 0.5
        py = (1 - uv[:, 1]) * H - 0.5
        x0, x1 = max(int(np.floor(px.min())) - 1, 0), min(int(np.ceil(px.max())) + 1, W - 1)
        y0, y1 = max(int(np.floor(py.min())) - 1, 0), min(int(np.ceil(py.max())) + 1, H - 1)
        if x1 < x0 or y1 < y0:
            continue
        den = (py[1] - py[2]) * (px[0] - px[2]) + (px[2] - px[1]) * (py[0] - py[2])
        if abs(den) < 1e-9:
            continue
        A = np.array([[px[1] - px[0], py[1] - py[0]], [px[2] - px[0], py[2] - py[0]]])
        ga = np.linalg.solve(A, [aa[1] - aa[0], aa[2] - aa[0]])
        gh = np.linalg.solve(A, [hh[1] - hh[0], hh[2] - hh[0]])
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        l0 = ((py[1] - py[2]) * (gx - px[2]) + (px[2] - px[1]) * (gy - py[2])) / den
        l1 = ((py[2] - py[0]) * (gx - px[2]) + (px[0] - px[2]) * (gy - py[2])) / den
        l2 = 1 - l0 - l1
        sa = amap[y0:y1 + 1, x0:x1 + 1]
        m = ((l0 >= 0) & (l1 >= 0) & (l2 >= 0)) | ((l0 >= -0.05) & (l1 >= -0.05) & (l2 >= -0.05) & np.isnan(sa))
        sa[m] = (l0 * aa[0] + l1 * aa[1] + l2 * aa[2])[m]
        hmap[y0:y1 + 1, x0:x1 + 1][m] = (l0 * hh[0] + l1 * hh[1] + l2 * hh[2])[m]
        pa[y0:y1 + 1, x0:x1 + 1][m] = max(np.hypot(*ga), 1e-6)
        ph[y0:y1 + 1, x0:x1 + 1][m] = max(np.hypot(*gh), 1e-6)

ok = ~np.isnan(amap)
rgb = im[..., :3]
if MEDIR:
    yel = (rgb[..., 0] > 150) & (rgb[..., 2] < 100)
    av = amap[ok]
    yv = yel[ok]
    for b in np.arange(-0.04, 0.04, 0.001):
        sel = (av >= b) & (av < b + 0.001)
        if sel.sum() > 30:
            print(f'{b*1000:6.1f} mm  {yv[sel].mean():.2f}')
    sys.exit()

dist, (iy, ix) = ndimage.distance_transform_edt(~ok, return_indices=True)
use = dist <= 6
A_ = amap[iy, ix]
H_ = hmap[iy, ix]
PA = pa[iy, ix]
PH = ph[iy, ix]


def banda(val, lo, hi, pix):
    return np.clip(np.minimum(val - lo, hi - val) / pix + 0.5, 0, 1)


da = np.abs(A_ - OFF)
t_am = banda(da, -1, LARG / 2, PA)
t_fi = banda(da, LARG / 2, LARG / 2 + FIL_L, PA)
t_pe = np.zeros((H, W))
for hp in PESPONTOS:
    t_pe = np.maximum(t_pe, banda(H_, hp - PESP_L / 2, hp + PESP_L / 2, PH))
cor = np.broadcast_to(GRAF, rgb.shape).copy()
cor = cor * (1 - t_fi[..., None]) + FILETE * t_fi[..., None]
cor = cor * (1 - t_am[..., None]) + AMAR * t_am[..., None]
# pesponto por cima de tudo, mais escuro sobre o amarelo (linha da costura)
pc = np.where(t_am[..., None] > 0.5, AMAR * 0.72, PESP)
cor = cor * (1 - t_pe[..., None]) + pc * t_pe[..., None]
rgb[use] = cor[use]

# braguilha (ficha img0): costura central escura do cós ao gancho + pesponto em "J" do lado
# ESQUERDO do personagem (+x), visível abaixo da barra da camiseta (y 0,741 m).
Y_CAM = 0.741    # barra da camiseta (cam_1006.obj, y mínimo)
J_DX, J_Y1, J_R = 0.022, 0.690, 0.016
CENT = np.array([46, 46, 50.])
JLUZ = np.array([108, 108, 112.])
fx = np.full((H, W), np.nan)
fy = np.full((H, W), np.nan)
fp = np.full((H, W), np.nan)
for f in F:
    for k in range(1, len(f) - 1):
        t = (f[0], f[k], f[k + 1])
        vi = [a for a, b in t]
        P = V[vi]
        nf = np.cross(P[1] - P[0], P[2] - P[0])
        if nf[2] <= 0 or np.abs(P[:, 0] - cx).min() > 0.06 or P[:, 1].max() < 0.63:
            continue
        uv = np.array([VT[b] for a, b in t])
        px = uv[:, 0] * W - 0.5
        py = (1 - uv[:, 1]) * H - 0.5
        x0, x1 = max(int(np.floor(px.min())) - 1, 0), min(int(np.ceil(px.max())) + 1, W - 1)
        y0, y1 = max(int(np.floor(py.min())) - 1, 0), min(int(np.ceil(py.max())) + 1, H - 1)
        den = (py[1] - py[2]) * (px[0] - px[2]) + (px[2] - px[1]) * (py[0] - py[2])
        if x1 < x0 or y1 < y0 or abs(den) < 1e-9:
            continue
        A = np.array([[px[1] - px[0], py[1] - py[0]], [px[2] - px[0], py[2] - py[0]]])
        q = np.stack([P[:, 0] - cx, P[:, 1]], 1)
        g1 = np.linalg.solve(A, q[1:] - q[0])
        pix = max(np.abs(g1).max(), 1e-6)
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        l0 = ((py[1] - py[2]) * (gx - px[2]) + (px[2] - px[1]) * (gy - py[2])) / den
        l1 = ((py[2] - py[0]) * (gx - px[2]) + (px[0] - px[2]) * (gy - py[2])) / den
        l2 = 1 - l0 - l1
        m = (l0 >= -0.02) & (l1 >= -0.02) & (l2 >= -0.02)
        fx[y0:y1 + 1, x0:x1 + 1][m] = (l0 * q[0, 0] + l1 * q[1, 0] + l2 * q[2, 0])[m]
        fy[y0:y1 + 1, x0:x1 + 1][m] = (l0 * q[0, 1] + l1 * q[1, 1] + l2 * q[2, 1])[m]
        fp[y0:y1 + 1, x0:x1 + 1][m] = pix
okf = ~np.isnan(fx)
X_, Y_, P_ = fx[okf], fy[okf], fp[okf]
# costura central
d_c = np.where(Y_ <= Y_CAM + 0.01, np.abs(X_), 9)
# J: reta x = J_DX de Y_CAM até J_Y1 + J_R, depois quarto de círculo até o centro
cyc = J_Y1 + J_R
d_ret = np.where((Y_ >= cyc) & (Y_ <= Y_CAM + 0.01), np.abs(X_ - J_DX), 9)
rr = np.hypot(X_ - (J_DX - J_R), Y_ - cyc)
quad = (X_ >= J_DX - J_R) & (Y_ <= cyc)
d_arc = np.where(quad, np.abs(rr - J_R), 9)
# trecho do arco até o centro (de J_DX-J_R até 0)
d_lig = np.where((X_ >= 0) & (X_ <= J_DX - J_R), np.abs(Y_ - J_Y1), 9)
d_j = np.minimum(np.minimum(d_ret, d_arc), d_lig)
t_c = np.clip((0.00045 - d_c) / P_ + 0.5, 0, 1)
t_j = np.clip((0.00045 - d_j) / P_ + 0.5, 0, 1)
# sombra do vinco: linha escura 0,9 mm para dentro do J
t_js = np.clip((0.00045 - np.abs(d_j - 0.0009)) / P_ + 0.5, 0, 1) * (np.hypot(X_ - 0, 0) >= 0)
c = rgb[okf]
c = c * (1 - t_js[:, None] * 0.6) + CENT * (t_js[:, None] * 0.6)
c = c * (1 - t_j[:, None]) + JLUZ * t_j[:, None]
c = c * (1 - t_c[:, None]) + CENT * t_c[:, None]
rgb[okf] = c
im[..., :3] = rgb
Image.fromarray(im.clip(0, 255).astype(np.uint8)).save(DST)
print('texels amarelo', int((t_am[use] > 0.5).sum()), 'filete', int((t_fi[use] > 0.5).sum()), 'pesponto', int((t_pe[use] > 0.5).sum()))
