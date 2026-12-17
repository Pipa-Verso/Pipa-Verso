import bpy, numpy as np
mo = bpy.data.objects['Molde_Digo']; me = mo.data
img = [n.image for m in me.materials for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image and not any(k in n.image.name.lower() for k in ('normal','metal','rough'))][0]
W, H = img.size; px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
uv = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
vi = np.zeros(len(me.loops), dtype=np.int64); me.loops.foreach_get('vertex_index', vi)
cor = np.zeros((len(me.vertices), 3)); cor[vi] = px[np.clip((uv[:, 1] * H).astype(int), 0, H - 1), np.clip((uv[:, 0] * W).astype(int), 0, W - 1), :3]
P = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get('co', P); P = P.reshape(-1, 3)
lum = cor.mean(1); sat = cor.max(1) - cor.min(1)
branco = (lum > 0.75) & (sat < 0.12) & (P[:, 2] > 1.28) & (P[:, 2] < 1.45) & (P[:, 1] < -0.05)
for s in (1, -1):
    q = P[branco & (np.sign(P[:, 0]) == s)]
    print('olho', 'esq' if s > 0 else 'dir', len(q), q.mean(0).round(4) if len(q) else None, 'larg', np.ptp(q[:,0]).round(3) if len(q) else 0, 'alt', np.ptp(q[:,2]).round(3) if len(q) else 0)
pele = np.load('molde_pele_mask.npy')
cab = P[pele & (P[:, 2] > 1.17)]
print('queixo (pele mais baixa da frente)', cab[cab[:, 1] < -0.08][:, 2].min().round(4), 'topo', P[P[:,2]>1.2][:,2].max().round(4))
nariz = cab[np.abs(cab[:, 0]) < 0.02]; i = nariz[:, 1].argmin(); print('ponta do nariz', nariz[i].round(4))
