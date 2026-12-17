# Passo D3: pálpebras sem tinta do olho. Na textura do rosto, perto do anel do olho (até 1,2 cm), todo pixel que não
# tem cor de pele (branco do olho, íris, contorno escuro) recebe a pele vizinha. Sobrancelhas ficam fora do raio.
import bpy, numpy as np, json
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
TEX = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/texturas/"
z = np.load(D + "ajuste_fino.npz"); inv, nv = z['inv'], z['nv']; X = z['X']
ro = bpy.data.objects['D_rosto']; me = ro.data
P = np.array([v.co for v in me.shape_keys.key_blocks[0].data])
anel = np.vstack([X[z['aneisE']], X[z['aneisD']]])
d = np.sqrt(((P[:, None] - anel[None]) ** 2).sum(-1)).min(1)
mexe = np.zeros(len(P), bool)
for ch in ('EYES_CLOSED_L', 'EYES_CLOSED_R'):
    F_ = np.array([v.co for v in me.shape_keys.key_blocks[ch].data]); mexe |= np.linalg.norm(F_ - P, axis=1) > 0.002
perto = (d < 0.012) | mexe
print('vértices que mexem ao piscar', int(mexe.sum()))
im = bpy.data.images['pele_rosto_cor']; res = im.size[0]
a = np.empty(res * res * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(res, res, 4); c = a[..., :3]
uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 3, 2) * res
vi = np.empty(len(me.loops), np.int64); me.loops.foreach_get('vertex_index', vi); vi = vi.reshape(-1, 3)
regiao = np.zeros((res, res), bool)
for t, ids in zip(uv, vi):
    if not perto[ids].any(): continue
    x0, y0 = np.floor(t.min(0)).astype(int); x1, y1 = np.ceil(t.max(0)).astype(int)
    yy, xx = np.mgrid[max(y0, 0):min(y1, res - 1) + 1, max(x0, 0):min(x1, res - 1) + 1]
    px, py = xx + .5, yy + .5; (ax, ay), (bx, by), (cx, cy) = t
    den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
    if abs(den) < 1e-12: continue
    l1 = ((by - cy) * (px - cx) + (cx - bx) * (py - cy)) / den; l2 = ((cy - ay) * (px - cx) + (ax - cx) * (py - cy)) / den
    regiao[yy, xx] |= (l1 >= -.05) & (l2 >= -.05) & (1 - l1 - l2 >= -.05)
V = c.max(-1); S = (c.max(-1) - c.min(-1)) / np.maximum(V, 1e-4)
regiao &= ~(V < 0.45)  # sobrancelha pintada fica
pele = (c[..., 0] > c[..., 1]) & (c[..., 1] > c[..., 2]) & (S > 0.22) & (S < 0.65) & (V > 0.55)
ruim = regiao.copy()
ok = regiao & pele
print('pixels de pálpebra repintados', int(ruim.sum()), 'de', int(regiao.sum()))
# faixa em volta da região (pele boa) -> cor única na pálpebra, borda suavizada
faixa = regiao.copy()
for _ in range(12):
    faixa = faixa | np.roll(faixa, 1, 0) | np.roll(faixa, -1, 0) | np.roll(faixa, 1, 1) | np.roll(faixa, -1, 1)
faixa &= ~regiao & pele
tom = np.median(c[faixa], axis=0)
print('tom da pálpebra', tom.round(3), 'faixa px', int(faixa.sum()))
# transição suave: alfa 1 dentro (a 12 px da borda), descendo até 0 a 14 px fora
def dil(m):
    return m | np.roll(m, 1, 0) | np.roll(m, -1, 0) | np.roll(m, 1, 1) | np.roll(m, -1, 1)
alfa = regiao.astype(np.float32) * 0.5
fora = regiao.copy(); dentro_ = regiao.copy()
for k in range(1, 15):
    fora2 = dil(fora); alfa[fora2 & ~fora] = 0.5 * (1 - k / 15); fora = fora2
for k in range(1, 13):
    ero = ~dil(~dentro_); alfa[dentro_ & ~ero] = 0.5 + 0.5 * (k - 1) / 12; dentro_ = ero
alfa[dentro_] = 1.0
alfa *= (c.max(-1) > 0.08) | regiao
c[:] = c * (1 - alfa[..., None]) + tom * alfa[..., None]
a[..., :3] = c; im.pixels.foreach_set(a.ravel()); im.update(); im.save()
# normal: mesma região fica plana (o relevo do olho pintado do Digo virava serrilhado na pálpebra fechada)
imn = bpy.data.images['pele_rosto_normal']; an = np.empty(res * res * 4, np.float32); imn.pixels.foreach_get(an); an = an.reshape(res, res, 4)
an[..., :3] = an[..., :3] * (1 - alfa[..., None]) + np.array([0.5, 0.5, 1.0]) * alfa[..., None]
imn.pixels.foreach_set(an.ravel()); imn.update(); imn.save()
print('ok')
