"""Faixa amarela lateral da bermuda do Otávio, calculada pela geometria (OBJ exportado pela interface).
Uso: python faixa_bermuda.py bermuda.obj saida.png [largura_m] [desloc_frente_m]
Textura nova = grafite liso + faixa reta centrada na costura lateral de cada perna (largura em arco, metros)."""
import sys
import numpy as np
from PIL import Image

OBJ, DST = sys.argv[1], sys.argv[2]
LARG = float(sys.argv[3]) if len(sys.argv) > 3 else 0.032
# deslocamento do centro da faixa para a frente (m, em arco): na ficha a faixa aparece na borda vista de frente (10/12/2026)
OFF = float(sys.argv[4]) if len(sys.argv) > 4 else 0.0
GRAF = np.array([74, 74, 76.]); AMAR = np.array([224, 160, 32.])
W = H = 2048

V = []; VT = []; F = []
for ln in open(OBJ):
    p = ln.split()
    if not p: continue
    if p[0] == 'v': V.append([float(x) for x in p[1:4]])
    elif p[0] == 'vt': VT.append([float(x) for x in p[1:3]])
    elif p[0] == 'f': F.append([(int(q.split('/')[0]) - 1, int(q.split('/')[1]) - 1) for q in p[1:]])
V = np.array(V); VT = np.array(VT)
# OBJ: x = lado, y = altura, z = frente
cx = (V[:, 0].min() + V[:, 0].max()) / 2
lado = np.sign(V[:, 0] - cx)
arc = np.zeros(len(V)); radial = np.zeros((len(V), 3))
for s in (-1, 1):
    m = lado == s
    P = V[m]
    # centro da perna por altura: média robusta em fatias, depois polinômio suave (sem degraus)
    ys = np.round(P[:, 1] / 0.01)
    yc = []; xc = []; zc = []
    for y in np.unique(ys):
        Q = P[ys == y]
        if len(Q) < 6: continue
        yc.append(Q[:, 1].mean()); xc.append((np.percentile(Q[:, 0], 2) + np.percentile(Q[:, 0], 98)) / 2)
        zc.append((np.percentile(Q[:, 2], 2) + np.percentile(Q[:, 2], 98)) / 2)
    px_ = np.polyfit(yc, xc, 3); pz_ = np.polyfit(yc, zc, 3)
    dx = s * (P[:, 0] - np.polyval(px_, P[:, 1])); dz = P[:, 2] - np.polyval(pz_, P[:, 1])
    r = np.hypot(dx, dz); th = np.arctan2(dz, dx)
    a_ = r * th
    radial[m] = np.stack([s * dx / np.maximum(r, 1e-6), np.zeros_like(r), dz / np.maximum(r, 1e-6)], 1)
    arc[m] = a_

img = np.zeros((H, W)); peso = np.zeros((H, W))
for f in F:
    tris = [(f[0], f[k], f[k + 1]) for k in range(1, len(f) - 1)]
    for t in tris:
        vi = [a for a, b in t]
        aa = arc[vi]
        if aa.max() - aa.min() > 0.08: continue  # costura de trás (salto de ângulo)
        if np.abs(aa - OFF).min() > LARG: continue
        nf = np.cross(V[vi[1]] - V[vi[0]], V[vi[2]] - V[vi[0]])
        if np.dot(nf, radial[vi].mean(0)) <= 0: continue  # face de dentro (forro/bolso)
        uv = np.array([VT[b] for a, b in t])
        px = uv[:, 0] * W - 0.5; py = (1 - uv[:, 1]) * H - 0.5
        x0, x1 = max(int(np.floor(px.min())) - 1, 0), min(int(np.ceil(px.max())) + 1, W - 1)
        y0, y1 = max(int(np.floor(py.min())) - 1, 0), min(int(np.ceil(py.max())) + 1, H - 1)
        if x1 < x0 or y1 < y0: continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        den = (py[1] - py[2]) * (px[0] - px[2]) + (px[2] - px[1]) * (py[0] - py[2])
        if abs(den) < 1e-12: continue
        l0 = ((py[1] - py[2]) * (gx - px[2]) + (px[2] - px[1]) * (gy - py[2])) / den
        l1 = ((py[2] - py[0]) * (gx - px[2]) + (px[0] - px[2]) * (gy - py[2])) / den
        l2 = 1 - l0 - l1
        m = (l0 >= -0.05) & (l1 >= -0.05) & (l2 >= -0.05)
        val = l0 * aa[0] + l1 * aa[1] + l2 * aa[2]
        # tamanho do texel em metros para borda antisserrilhada
        du = np.hypot(px[1] - px[0], py[1] - py[0]) + 1e-6
        dm = np.linalg.norm(V[vi[1]] - V[vi[0]])
        pix = max(dm / du, 1e-5)
        t_ = np.clip((LARG / 2 - np.abs(val - OFF)) / pix + 0.5, 0, 1)
        sub = img[y0:y1 + 1, x0:x1 + 1]
        sub[m] = np.maximum(sub[m], t_[m])
rgb = GRAF[None, None] * (1 - img[..., None]) + AMAR[None, None] * img[..., None]
out = np.dstack([rgb, np.full((H, W), 255.)])
Image.fromarray(out.clip(0, 255).astype(np.uint8)).save(DST)
print('texels faixa', int((img > 0.5).sum()))
