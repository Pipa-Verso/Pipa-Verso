import bpy, numpy as np
from PIL import Image
a = np.array(Image.open(r"D:/Pipa Verse/Pipa-Verse/Roupas/tex/Camiseta_Digo_AlbedoTransparency_antes.png").convert('RGB')); H, W = a.shape[:2]
o = bpy.data.objects['Camiseta_Digo_M']; me = o.data; uv = me.uv_layers['map1'].data
for fi in (1469, 3429):
    p = me.polygons[fi]; U = np.array([uv[l].uv[:] for l in p.loop_indices])
    print(fi, 'peça', me.attributes['peca'].data[fi].value, 'uv', np.round(U, 4).tolist(), 'área uv px²', round(abs(np.cross(U[1]-U[0], U[2]-U[0])) / 2 * W * H, 2))
    for s in [U.mean(0)] + list(U):
        x = int(np.clip(s[0], 0, .9999) * W); y = int(np.clip(1 - s[1], 0, .9999) * H); print('   ', a[y, x])
    print('   uv layers', me.uv_layers.keys(), 'ativa render', [l.name for l in me.uv_layers if l.active_render])
