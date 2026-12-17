# P02b (23/11): máscara da TERRA em volta do campão (o que o Eduardo pediu no t10 de 12/11) sobre o piso da praça. Fora dela volta o
# intertravado de antes. Mundo XZ: caixa x 620..920, z -50..130, 0,5 m/px (600 × 360). Valor 1 = terra; borda suave de BORDA m.
# Região = até D metros das arestas do Passeio_do_campao (o anel de concreto em volta do gramado). Uso: python gerar_mascara.py [D] [BORDA]
import sys, math, re
sys.path.insert(0, '../p02_pista_concreto')
from ler_malha import ler
from collections import Counter
import numpy as np
from PIL import Image
D = float(sys.argv[1]) if len(sys.argv) > 1 else 8.0; BORDA = float(sys.argv[2]) if len(sys.argv) > 2 else 1.5
R = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/'
X0, Z0, W, H, PX = 620.0, -50.0, 300.0, 180.0, 0.5
_, pq, pt, _, _ = ler(R + 'Malhas/Campao.asset', 1)   # Passeio_do_campao (local; pivô 771,0,40)
c = Counter()
for a, b, cc in pt:
    for e in ((a, b), (b, cc), (cc, a)): c[tuple(sorted(e))] += 1
seg = np.array([(pq[a][0] + 771, pq[a][2] + 40, pq[b][0] + 771, pq[b][2] + 40) for (a, b), k in c.items() if k == 1])
nx, nz = int(W / PX), int(H / PX)
xs = X0 + (np.arange(nx) + 0.5) * PX; zs = Z0 + (np.arange(nz) + 0.5) * PX
GX, GZ = np.meshgrid(xs, zs)
dmin = np.full(GX.shape, 1e9)
for ax, az, bx, bz in seg:
    dx, dz = bx - ax, bz - az; L = dx * dx + dz * dz
    t = np.clip(((GX - ax) * dx + (GZ - az) * dz) / (L if L > 0 else 1), 0, 1)
    dmin = np.minimum(dmin, np.hypot(GX - ax - t * dx, GZ - az - t * dz))
m = np.clip((D + BORDA / 2 - dmin) / BORDA, 0, 1)
# linha 0 da imagem = z mais ALTO? Não: a textura do Unity tem v=0 embaixo; gravamos com a linha 0 = z0 e invertemos no PNG
img = (m[::-1] * 255).astype(np.uint8)
Image.fromarray(img, 'L').save('novo/Piso_terra_mascara.png')
print(f'máscara {nx}x{nz}, D={D} m, borda={BORDA} m, area terra ~ {m.sum() * PX * PX:.0f} m2, segmentos {len(seg)}')
