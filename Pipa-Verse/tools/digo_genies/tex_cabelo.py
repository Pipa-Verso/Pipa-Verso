# 29/10/2026 — defeitos da textura do Meshy na cabeça do Digo (pedido do Eduardo: "arrume esses defeitos que vieram do meshy"):
#  - cabelo: salpicos cor de pele e riscos vermelhos no meio dos fios -> cor escura do próprio cabelo (mediana do triângulo);
#  - pele perto da mandíbula: marquinhas escuras em V -> cor da pele em volta.
# Só mexe na cópia da textura (digo_cabeca_cor), triângulo por triângulo (UV exato).
import bpy, numpy as np

ob = bpy.data.objects['Digo_cabeca']; me = ob.data
img = bpy.data.images['digo_cabeca_cor']
W, H = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
uv = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
P = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get('co', P); P = P.reshape(-1, 3)
lum = px[..., :3].mean(2)
r, g, b = px[..., 0], px[..., 1], px[..., 2]
n_cab = n_pele = 0
uso_outro = np.zeros((H, W), bool)
tris = []
for f in me.polygons:
    if f.material_index != 0: continue
    t = uv[list(f.loop_indices)] * [W, H]
    q = P[list(f.vertices)]
    for k in range(1, len(t) - 1):
        A, B, C = t[0], t[k], t[k + 1]
        x0, y0 = np.floor(np.minimum(np.minimum(A, B), C)).astype(int); x1, y1 = np.ceil(np.maximum(np.maximum(A, B), C)).astype(int)
        x0, y0 = max(0, x0 - 1), max(0, y0 - 1); x1, y1 = min(W - 1, x1 + 1), min(H - 1, y1 + 1)
        if x1 < x0 or y1 < y0: continue
        X, Y = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        d = (B[1] - C[1]) * (A[0] - C[0]) + (C[0] - B[0]) * (A[1] - C[1])
        if abs(d) < 1e-9: continue
        l1 = ((B[1] - C[1]) * (X - C[0]) + (C[0] - B[0]) * (Y - C[1])) / d
        l2 = ((C[1] - A[1]) * (X - C[0]) + (A[0] - C[0]) * (Y - C[1])) / d
        m = (l1 >= -0.05) & (l2 >= -0.05) & (1 - l1 - l2 >= -0.05)
        if m.sum() < 2: continue
        bl = (slice(y0, y1 + 1), slice(x0, x1 + 1))
        Lb = lum[bl]; Rb, Gb, Bb = r[bl], g[bl], b[bl]
        escuro = m & (Lb < 0.16)
        frente = q[:, 1].mean() < -0.06 and q[:, 2].mean() < 1.45   # olhos e sobrancelhas (escuros também) ficam fora
        atras = q[:, 1].mean() > 0.03 or q[:, 2].mean() > 1.44   # nuca/topo: pontas dos cachos são meio escuras, meio claras
        cabelo = escuro.sum() >= (0.25 if atras else 0.55) * m.sum() and not frente
        if not cabelo:
            uo = uso_outro[bl]; uo |= m; uso_outro[bl] = uo
        else:
            tris.append((bl, m, escuro, q[:, 2].mean() > 1.42))
        if cabelo: continue
        if q[:, 2].max() < 1.30:
            # pele baixa (mandíbula/pescoço): marquinhas escuras no meio da pele viram a pele do triângulo
            pele = m & (Gb > Rb * 0.45) & (Lb > 0.35)
            if pele.sum() >= 0.7 * m.sum():
                ruim = m & (Lb < np.median(Lb[pele]) * 0.75)
                if ruim.any():
                    tom = np.median(px[bl][pele][:, :3], 0)
                    blk = px[bl]; blk[ruim, :3] = tom; px[bl] = blk; n_pele += int(ruim.sum())
# cabelo: só pixel que nenhum triângulo de pele usa; troca só tom de pele (pele aparecendo) e vermelho vivo
for bl, m, escuro, topo in tris:
    Lb = lum[bl]; Rb, Gb, Bb = r[bl], g[bl], b[bl]
    livre = m & ~uso_outro[bl]
    vermelho = (m if topo else livre) & (Rb > Gb * 2.0) & (Rb > 0.12)   # no topo só há cabelo e careca (sem bochecha)       # vermelho vivo; só pixel que é só do cabelo (a bochecha usa pixels de triângulos de cabelo)
    ruim = (livre & (Gb > Rb * 0.42) & (Rb > Bb * 1.3) & (Lb > 0.28)) | vermelho
    if ruim.any() and escuro.any():
        tom = np.median(px[bl][escuro][:, :3], 0)
        blk = px[bl]; blk[ruim, :3] = tom; px[bl] = blk; n_cab += int(ruim.sum())
img.pixels.foreach_set(px.ravel()); img.update(); img.save()
print('pixels corrigidos: cabelo', n_cab, 'pele', n_pele)
