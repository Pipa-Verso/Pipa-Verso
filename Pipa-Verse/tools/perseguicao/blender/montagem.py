# Junta várias fotos (PNG) numa grade (numpy + imagens do Blender) e grava um PNG. montar(lista, colunas, saida, escala=0.5)
import bpy, numpy as np
def montar(lista, colunas, saida, escala=0.5):
    ims = []
    for p in lista:
        im = bpy.data.images.load(p, check_existing=False)
        w, h = im.size; a = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)
        bpy.data.images.remove(im)
        if escala != 1.0:
            sx = max(1, int(round(1 / escala))); a = a[::sx, ::sx]
        ims.append(a)
    h, w = ims[0].shape[:2]; lin = (len(ims) + colunas - 1) // colunas
    G = np.ones((lin * h, colunas * w, 4), dtype=np.float32)
    for i, a in enumerate(ims):
        r, c = divmod(i, colunas); r = lin - 1 - r          # pixels do Blender começam embaixo
        G[r * h:(r + 1) * h, c * w:(c + 1) * w] = a[:h, :w]
    out = bpy.data.images.new("montagem_tmp", colunas * w, lin * h, alpha=True)
    out.pixels = G.ravel(); out.filepath_raw = saida; out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)
    return saida
