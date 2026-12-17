# repinta com a cor da pele os pixels vermelhos da gola que ficaram na textura do pé do pescoço da cabeça (cópia da textura)
import bpy, numpy as np
ob = bpy.data.objects['Digo_cabeca']; me = ob.data
mo = bpy.data.objects['Molde_Digo']
src = [n.image for m in mo.data.materials for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image
       and not any(k in n.image.name.lower() for k in ('normal', 'metal', 'rough'))][0]
img = bpy.data.images.get('digo_cabeca_cor')
if img is None:
    img = src.copy(); img.name = 'digo_cabeca_cor'
W, H = img.size
px = np.array(src.pixels[:], dtype=np.float32).reshape(H, W, 4)
uv = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
P = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get('co', P); P = P.reshape(-1, 3)
zmin = P[:, 2].min()
mask = np.zeros((H, W), bool)
for f in me.polygons:
    q_ = P[list(f.vertices)]
    if f.material_index != 0 or q_[:, 2].max() > 1.285 or (np.abs(q_[:, 0]).max() < 0.035 and q_[:, 1].min() < -0.10): continue   # sem lábios
    t = uv[list(f.loop_indices)] * [W, H]
    for k in range(1, len(t) - 1):            # triângulos exatos (antes era o retângulo e pegava o rosto)
        A, B, Cc = t[0], t[k], t[k + 1]
        x0, y0 = np.floor(np.minimum(np.minimum(A, B), Cc)).astype(int); x1, y1 = np.ceil(np.maximum(np.maximum(A, B), Cc)).astype(int)
        x0, y0 = max(0, x0 - 1), max(0, y0 - 1); x1, y1 = min(W - 1, x1 + 1), min(H - 1, y1 + 1)
        if x1 < x0 or y1 < y0: continue
        X, Y = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        d = (B[1] - Cc[1]) * (A[0] - Cc[0]) + (Cc[0] - B[0]) * (A[1] - Cc[1])
        if abs(d) < 1e-9: continue
        l1 = ((B[1] - Cc[1]) * (X - Cc[0]) + (Cc[0] - B[0]) * (Y - Cc[1])) / d
        l2 = ((Cc[1] - A[1]) * (X - Cc[0]) + (A[0] - Cc[0]) * (Y - Cc[1])) / d
        dentro = (l1 >= -0.02) & (l2 >= -0.02) & (1 - l1 - l2 >= -0.02)
        mask[y0:y1 + 1, x0:x1 + 1] |= dentro
r, g, b = px[..., 0], px[..., 1], px[..., 2]
pele = (g > r * 0.42) & (r > 0.3)
tom = np.median(px[mask & pele][:, :3], 0)
verm = mask & (g < r * 0.53) & (b < r * 0.45) & (r > 0.2) & ~((g > r * 0.42) & (np.abs(g / np.maximum(r, 1e-3) - 0.6) < 0.06))
px[verm, :3] = tom
img.pixels.foreach_set(px.ravel()); img.update()
img.filepath_raw = r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/tex/digo_cabeca_cor.png"; img.file_format = 'PNG'
import os; os.makedirs(os.path.dirname(img.filepath_raw), exist_ok=True); img.save()
# a cabeça usa a cópia (material próprio, o do Meshy de referência não muda)
if me.materials[0].name != 'Digo_cabeca':
    m2 = me.materials[0].copy(); m2.name = 'Digo_cabeca'; me.materials[0] = m2
m2 = me.materials[0]
for n in m2.node_tree.nodes:
    if n.type == 'TEX_IMAGE' and n.image in (src, img): n.image = img
print('pixels repintados', int(verm.sum()), 'região', int(mask.sum()), 'tom', tom.round(3))
