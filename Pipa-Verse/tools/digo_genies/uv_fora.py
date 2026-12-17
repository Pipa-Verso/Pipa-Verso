# 30/10/2026 — triângulos com UV fora das ilhas da textura (o decimate deixou alguns): pegavam o fundo da imagem e
# apareciam como pontinho no tecido. Cada canto desses triângulos recebe o UV do mesmo vértice num triângulo vizinho bom.
import bpy, numpy as np
from PIL import Image
D = r"D:/Pipa Verse/Pipa-Verse/Roupas/tex/"


def corrigir(o, peca):
    a = np.array(Image.open(D + peca + '_AlbedoTransparency_antes.png').convert('RGB'))
    fundo = a.max(2) < 3; H, W = fundo.shape
    me = o.data; uv = me.uv_layers['map1'].data
    ruins = []
    for p in me.polygons:
        U = np.array([uv[l].uv[:] for l in p.loop_indices]); c = U.mean(0)
        amostras = [c] + [c + (u - c) * 0.6 for u in U]         # centro e perto de cada canto
        for s_ in amostras:
            x = int(np.clip(s_[0], 0, 0.9999) * W); y = int(np.clip(1 - s_[1], 0, 0.9999) * H)
            if fundo[y, x]: ruins.append(p.index); break
    rs = set(ruins); uv_bom = {}
    for p in me.polygons:
        if p.index in rs: continue
        for l in p.loop_indices: uv_bom.setdefault(me.loops[l].vertex_index, uv[l].uv.copy())
    feitos = 0
    for i in ruins:
        p = me.polygons[i]
        if all(me.loops[l].vertex_index in uv_bom for l in p.loop_indices):
            for l in p.loop_indices: uv[l].uv = uv_bom[me.loops[l].vertex_index]
            feitos += 1
    return dict(fora=len(ruins), corrigidos=feitos)
