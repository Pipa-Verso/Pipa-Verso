"""T06/T07: mapa visto de cima de uma janela da cidade: cor = material da face mais alta; vermelho = célula onde a face mais
alta tem outra face de outro objeto/submalha a menos de 2 cm (piscar); azul = a de cima cobre outra a 2-25 cm.
Uso: python mapa_topo.py chao.pkl x0 x1 z0 z1 cel saida.png [legenda.txt]"""
import sys, pickle, numpy as np, hashlib
from PIL import Image
sys.path.insert(0, __import__('os').path.dirname(__file__))
import sobrepostos as S
pk, x0, x1, z0, z1, cel, out = sys.argv[1], *map(float, sys.argv[2:7]), sys.argv[7]
S.CEL = cel
P = pickle.load(open(pk, 'rb'))
W = int((x1 - x0) / cel); H = int((z1 - z0) / cel)
top = np.full((H, W), -1e9); topid = np.full((H, W), -1); seg = np.full((H, W), -1e9); segid = np.full((H, W), -1)
for i, p in enumerate(P):
    if not p['ativo']: continue
    t = p['tri']
    if t[:, :, 0].max() < x0 or t[:, :, 0].min() > x1 or t[:, :, 2].max() < z0 or t[:, :, 2].min() > z1: continue
    if t[:, :, 1].min() > 1.5: continue
    k, y = S.rasterizar(t)
    cx = (k >> 32); cz = (k & 0xffffffff).astype(np.uint32).astype(np.int32)
    ix = cx - int(np.floor(x0 / cel)); iz = cz.astype(np.int64) - int(np.floor(z0 / cel))
    m = (ix >= 0) & (ix < W) & (iz >= 0) & (iz < H) & (y < 1.5)
    for a, b, yy in zip(iz[m], ix[m], y[m]):
        if yy > top[a, b]:
            if topid[a, b] != i: seg[a, b], segid[a, b] = top[a, b], topid[a, b]
            top[a, b], topid[a, b] = yy, i
        elif yy > seg[a, b] and topid[a, b] != i:
            seg[a, b], segid[a, b] = yy, i
img = np.zeros((H, W, 3), np.uint8)
leg = {}
for a in range(H):
    for b in range(W):
        i = topid[a, b]
        if i < 0: continue
        nome = P[i]['mat'].split('/')[-1]
        h = hashlib.md5(nome.encode()).digest(); img[a, b] = (h[0] // 2 + 60, h[1] // 2 + 60, h[2] // 2 + 60); leg[nome] = tuple(img[a, b])
        dy = top[a, b] - seg[a, b]
        if segid[a, b] >= 0 and dy < 0.021: img[a, b] = (255, 0, 0)
img = img[::-1]
Image.fromarray(img).resize((W * 2, H * 2), Image.NEAREST).save(out)
if len(sys.argv) > 8:
    open(sys.argv[8], 'w').write('\n'.join('%s %s' % kv for kv in leg.items()))
