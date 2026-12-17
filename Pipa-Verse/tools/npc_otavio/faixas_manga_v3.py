"""Faixas das mangas v3 (10/12/2026).

v2 media a distância até o VÉRTICE mais próximo da bainha (salta na axila) e depois a
textura era engordada em espaço de UV (listras_largas.py): as duas coisas quebravam a
listra nas costuras de UV (degrau/entalhe/dobra apontados pelo reprovador).
Aqui d = distância ao PLANO da bainha, ao longo do eixo do braço. É linear em 3D, então
a interpolação por triângulo é exata e igual dos dois lados de qualquer costura; o
antisserrilhado usa a derivada de d por texel de cada triângulo (sem gradiente na textura).

Uso: python faixas_manga_v3.py camiseta.obj in.png out.png [medir]
"""
import sys
from collections import Counter
import numpy as np
from PIL import Image
from scipy import ndimage

OBJ, SRC, DST = sys.argv[1:4]
MEDIR = len(sys.argv) > 4
AZUL = np.array([37, 59, 120.])
CREME = np.array([228, 210, 165.])
# metros a partir da bainha: medidas das listras de 10/12 (modo medir), mesma largura
FAIXAS = [(0.0058, 0.0150), (0.0220, 0.0312)]
PIPA = (600, 1000, 600, 950)        # caixa da pipa na ilha do peito (x0,x1,y0,y1): não apagar
PIPA2 = (870, 1070, 1940, 2048)     # ponta da pipa na ilha do ombro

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
X = V[:, 0] - (V[:, 0].min() + V[:, 0].max()) / 2
TORSO = 0.165

im = np.array(Image.open(SRC).convert('RGBA')).astype(float)
H, W = im.shape[:2]
rgb = im[..., :3]

ec = Counter()
for f in F:
    vi = [a for a, b in f]
    for k in range(len(vi)):
        ec[tuple(sorted((vi[k], vi[(k + 1) % len(vi)])))] += 1

dmap = np.full((H, W), np.nan)
pmap = np.full((H, W), np.nan)   # metros por texel
for side in (1, -1):
    bedges = [e for e, c in ec.items() if c == 1 and side * X[e[0]] > TORSO - 0.03 and side * X[e[1]] > TORSO - 0.03]
    par = {}

    def fnd(a):
        while par.setdefault(a, a) != a:
            par[a] = par[par[a]]
            a = par[a]
        return a
    for a_, b_ in bedges:
        par[fnd(a_)] = fnd(b_)
    comp = {}
    for a_, b_ in bedges:
        comp.setdefault(fnd(a_), []).append((a_, b_))
    loop = max(comp.values(), key=lambda es: np.mean([side * X[a_] for a_, b_ in es]) if len(es) > 20 else -9)
    lv = np.array(sorted({i for e in loop for i in e}))
    hem = V[lv]
    hc = hem.mean(0)
    _, _, hv = np.linalg.svd(hem - hc)
    n = hv[2]
    if n[0] * side < 0:
        n = -n                       # aponta para fora (para a mão)
    d = (hc - V) @ n                 # metros da bainha para dentro da manga
    print(f'lado {side}: laço {len(loop)} arestas, normal {n.round(3)}, desvio do plano {np.abs((hem-hc)@n).max()*1000:.2f} mm')
    for f in F:
        vi = [a for a, b in f]
        if not all(side * X[i] > TORSO - 0.02 for i in vi):
            continue
        for k in range(1, len(f) - 1):
            t = (f[0], f[k], f[k + 1])
            uv = np.array([VT[b] for a, b in t])
            dd = np.array([d[a] for a, b in t])
            px = uv[:, 0] * W - 0.5
            py = (1 - uv[:, 1]) * H - 0.5
            x0, x1 = max(int(np.floor(px.min())), 0), min(int(np.ceil(px.max())), W - 1)
            y0, y1 = max(int(np.floor(py.min())), 0), min(int(np.ceil(py.max())), H - 1)
            if x1 < x0 or y1 < y0:
                continue
            den = (py[1] - py[2]) * (px[0] - px[2]) + (px[2] - px[1]) * (py[0] - py[2])
            if abs(den) < 1e-9:
                continue
            # gradiente de d por texel (constante no triângulo)
            A = np.array([[px[1] - px[0], py[1] - py[0]], [px[2] - px[0], py[2] - py[0]]])
            g = np.linalg.solve(A, [dd[1] - dd[0], dd[2] - dd[0]])
            pix = max(np.hypot(*g), 1e-6)
            gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
            l0 = ((py[1] - py[2]) * (gx - px[2]) + (px[2] - px[1]) * (gy - py[2])) / den
            l1 = ((py[2] - py[0]) * (gx - px[2]) + (px[0] - px[2]) * (gy - py[2])) / den
            l2 = 1 - l0 - l1
            sd = dmap[y0:y1 + 1, x0:x1 + 1]
            sp = pmap[y0:y1 + 1, x0:x1 + 1]
            m = ((l0 >= 0) & (l1 >= 0) & (l2 >= 0)) | ((l0 >= -0.05) & (l1 >= -0.05) & (l2 >= -0.05) & np.isnan(sd))
            sd[m] = (l0 * dd[0] + l1 * dd[1] + l2 * dd[2])[m]
            sp[m] = pix

ok = ~np.isnan(dmap)
if MEDIR:
    # bordas das faixas atuais: perfil de "creme" por d
    cre = (np.abs(rgb - AZUL).sum(-1) > 150)
    dv = dmap[ok]; cv = cre[ok]
    bins = np.arange(0, 0.05, 0.0005)
    h = [cv[(dv >= b) & (dv < b + 0.0005)].mean() if ((dv >= b) & (dv < b + 0.0005)).sum() > 20 else np.nan for b in bins]
    for b, v in zip(bins, h):
        print(f'{b*1000:5.1f} mm  {v:.2f}')
    sys.exit()

# apaga as listras antigas (todo creme fora das caixas da pipa) e repinta
cre = np.abs(rgb - AZUL).sum(-1) > 12
cre = ndimage.binary_dilation(cre, iterations=4)
guard = np.zeros((H, W), bool)
guard[PIPA[2]:PIPA[3], PIPA[0]:PIPA[1]] = True
guard[PIPA2[2]:PIPA2[3], PIPA2[0]:PIPA2[1]] = True
rgb[cre & ~guard] = AZUL

# sangra d e pix 6 texels para fora das ilhas (filtro da textura nas costuras)
dist, (iy, ix) = ndimage.distance_transform_edt(~ok, return_indices=True)
use = dist <= 6
dfull = dmap[iy, ix]
pfull = pmap[iy, ix]
t = np.zeros((H, W))
for a, b in FAIXAS:
    s = np.minimum(dfull - a, b - dfull) / pfull
    t = np.maximum(t, np.clip(s + 0.5, 0, 1))
t[~use | guard] = 0
rgb[:] = rgb * (1 - t[..., None]) + CREME * t[..., None]
im[..., :3] = rgb
Image.fromarray(im.clip(0, 255).astype(np.uint8)).save(DST)
print('texels de faixa', int((t > 0.5).sum()))
