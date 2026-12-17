# Passo A (20/10/2026): separa o Digo atual (malha única de 424 mil vértices) em regiões pela cor da textura + posição.
# Grava o atributo inteiro 'rotulo' por vértice e uma cor de conferência 'Rotulo_cor'. Salva cache em dados/rotulos.npz.
import bpy, numpy as np, colorsys, os
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
ob = bpy.data.objects['Digo_novo_malha']; me = ob.data
img = ob.material_slots[0].material.node_tree.nodes['Image Texture'].image
W, H = img.size
px = np.empty(W * H * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(H, W, 4)[:, :, :3]
nl = len(me.loops); nv = len(me.vertices)
uv = np.empty(nl * 2, np.float32); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
vi = np.empty(nl, np.int64); me.loops.foreach_get('vertex_index', vi)
xs = np.clip((uv[:, 0] % 1.0) * W, 0, W - 1).astype(np.int64); ys = np.clip((uv[:, 1] % 1.0) * H, 0, H - 1).astype(np.int64)
cl = px[ys, xs]
cor = np.zeros((nv, 3)); cnt = np.zeros(nv)
np.add.at(cor, vi, cl); np.add.at(cnt, vi, 1); cor /= np.maximum(cnt, 1)[:, None]
co = np.empty(nv * 3, np.float32); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
# cor linear -> sRGB para regras de HSV
srgb = np.where(cor <= 0.0031308, cor * 12.92, 1.055 * np.power(np.clip(cor, 0, 1), 1 / 2.4) - 0.055)
mx = srgb.max(1); mn = srgb.min(1); V = mx; S = np.where(mx > 1e-4, (mx - mn) / np.maximum(mx, 1e-4), 0)
r, g, b = srgb.T
Hh = np.zeros(nv)
d = np.maximum(mx - mn, 1e-6)
Hh = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) / 6.0
np.savez_compressed(D + "cores_vertice.npz", co=co, srgb=srgb)
x, y, z = co.T
print('nv', nv, 'z', z.min(), z.max())
for a, bnd in [(0, .06), (.06, .12), (.12, .2), (.2, .3), (.3, .36), (.36, .45), (.45, .6), (.6, .66), (.66, .9), (.9, 1.1), (1.1, 1.25), (1.25, 1.35), (1.35, 1.5), (1.5, 1.7)]:
    s = (z >= a) & (z < bnd)
    if s.sum() == 0: continue
    print(f'z {a:.2f}-{bnd:.2f} n={s.sum():6d} V={V[s].mean():.2f} S={S[s].mean():.2f} H={np.median(Hh[s]):.3f} '
          f'red={(((Hh[s] < .03) | (Hh[s] > .95)) & (S[s] > .55)).mean():.2f} white={((S[s] < .2) & (V[s] > .7)).mean():.2f} '
          f'skin={((Hh[s] > .02) & (Hh[s] < .12) & (S[s] > .3) & (S[s] < .8) & (V[s] > .45)).mean():.2f} dark={(V[s] < .3).mean():.2f} |x|max={np.abs(x[s]).max():.2f}')
