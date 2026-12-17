# Passo C2b: fecha a ponta do canto de fora do olho (o globo aparecia por ela). O vértice do canto entra 3 mm em direção
# ao centro do olho, os vizinhos de anel 1,5 mm, e a pele em volta acompanha com queda suave (6 mm). Vale para todas as formas.
import bpy, numpy as np
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
z = np.load(D + "ajuste_fino.npz"); inv, nv = z['inv'], z['nv']
ro = bpy.data.objects['D_rosto']; me = ro.data; kb = me.shape_keys.key_blocks
idx = inv[nv[0]:]
B = np.array([v.co for v in kb[0].data], np.float64)
desl = np.zeros_like(B)
for an in (z['aneisE'], z['aneisD']):
    vs = np.nonzero(np.isin(idx, an))[0]; cen = B[vs].mean(0)
    no_canto = idx[vs[np.argmax(np.abs(B[vs, 0]))]]
    # vizinhos de anel: os 2 nós do anel mais perto do canto
    nos = np.unique(idx[vs]); pos = np.array([B[idx == n][0] for n in nos])
    pc = B[idx == no_canto][0]
    dist = np.linalg.norm(pos - pc, axis=1); ordem = nos[np.argsort(dist)]
    passos = {ordem[0]: 0.006, ordem[1]: 0.0035, ordem[2]: 0.0035, ordem[3]: 0.0015, ordem[4]: 0.0015}
    for n, m_ in passos.items():
        p = B[idx == n][0]; dirc = cen - p; dirc[1] = 0; dirc /= np.linalg.norm(dirc)
        dv = dirc * m_
        dd = np.linalg.norm(B - p, axis=1); w = np.clip(1 - dd / 0.009, 0, 1) ** 2
        # o anel não puxa a si mesmo duas vezes: peso máximo por vértice
        cand = w[:, None] * dv
        troca = np.linalg.norm(cand, axis=1) > np.linalg.norm(desl, axis=1)
        desl[troca] = cand[troca]
for k in kb:
    a = np.empty(len(me.vertices) * 3, np.float32); k.data.foreach_get('co', a)
    k.data.foreach_set('co', (a.reshape(-1, 3) + desl).astype(np.float32).ravel())
me.update()
print('canto fechado; vértices mexidos', int((np.linalg.norm(desl, axis=1) > 1e-5).sum()))
