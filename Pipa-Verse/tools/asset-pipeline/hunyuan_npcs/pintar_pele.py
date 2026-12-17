"""Pinta no UV, com a cor da pele, as faces do corpo cobertas por roupa e os
texels que o bake deixou sem cor (pretos)."""
import bpy
import numpy as np
from segmentar import PECAS


def rotulo_faces_corpo(corpo):
    me = corpo.data
    lab_v = np.zeros(len(me.vertices), dtype=np.int32)
    for i, nome in enumerate(PECAS):
        g = corpo.vertex_groups.get('peca_' + nome)
        if g is None:
            continue
        for v in me.vertices:
            if any(x.group == g.index for x in v.groups):
                lab_v[v.index] = i
    coberta = np.zeros(len(me.polygons), bool)
    for p in me.polygons:
        lv = lab_v[list(p.vertices)]
        coberta[p.index] = (lv != PECAS.index('pele')).mean() >= 0.5
    return coberta


def pintar(corpo, img, cor_srgb, faces_mask):
    me = corpo.data
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    uv = np.empty(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
    alvo = np.array(list(cor_srgb) + [1.0], dtype=np.float32)
    for p in me.polygons:
        if not faces_mask[p.index]:
            continue
        pts = uv[list(p.loop_indices)] * [w, h]
        for k in range(1, len(pts) - 1):   # leque de triangulos
            tri = np.array([pts[0], pts[k], pts[k + 1]])
            x0, y0 = np.floor(tri.min(0)).astype(int) - 1
            x1, y1 = np.ceil(tri.max(0)).astype(int) + 1
            x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, w - 1), min(y1, h - 1)
            if x1 < x0 or y1 < y0:
                continue
            gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
            a, b, c = tri
            det = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
            if abs(det) < 1e-9:
                continue
            l1 = ((b[1] - c[1]) * (gx - c[0]) + (c[0] - b[0]) * (gy - c[1])) / det
            l2 = ((c[1] - a[1]) * (gx - c[0]) + (a[0] - c[0]) * (gy - c[1])) / det
            dentro = (l1 >= -0.02) & (l2 >= -0.02) & (1 - l1 - l2 >= -0.02)
            ys, xs = np.nonzero(dentro)
            px[ys + y0, xs + x0] = alvo
    # texels pretos que sobraram (raio do bake nao achou nada)
    preto = px[:, :, :3].max(2) < 0.02
    px[preto] = alvo
    img.pixels.foreach_set(px.ravel())
    img.update()
    img.pack()
    return int(preto.sum())
