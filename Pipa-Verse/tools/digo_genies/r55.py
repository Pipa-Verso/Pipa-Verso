import bpy, numpy as np
from PIL import Image
T = r"D:/Pipa Verse/Pipa-Verse/Roupas/tex/Camiseta_Digo_"
nor = np.array(Image.open(T + 'Normal.png').convert('RGB')).astype(int); ms = np.array(Image.open(T + 'MetallicSmoothness.png')).astype(int); H, W = nor.shape[:2]
print('normal mediana', np.median(nor.reshape(-1, 3), 0), 'ms canais', ms.shape)
o = bpy.data.objects['Camiseta_Digo_M']; me = o.data; uv = me.uv_layers['map1'].data
for fi in (1469, 3429):
    p = me.polygons[fi]; U = np.array([uv[l].uv[:] for l in p.loop_indices])
    x0, y0 = (U.min(0) * [W, H]).astype(int); x1, y1 = (U.max(0) * [W, H]).astype(int)
    bn = nor[H - y1:H - y0, x0:x1].reshape(-1, 3); bm = ms[H - y1:H - y0, x0:x1].reshape(-1, ms.shape[2] if ms.ndim == 3 else 1)
    print(fi, 'normal min', bn.min(0), 'max', bn.max(0), '| ms min', bm.min(0), 'max', bm.max(0))
    # z (azul) baixo = normal muito torta
    print('   pixels com azul < 150:', int((bn[:, 2] < 150).sum()), 'de', len(bn))
