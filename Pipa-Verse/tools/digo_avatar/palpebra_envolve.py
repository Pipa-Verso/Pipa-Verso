# Passo C4: pálpebra envolve o globo. Desfaz o aumento de 8% do globo; ajusta uma esfera a cada globo e, em todas as
# formas do rosto, empurra para fora da esfera (raio + 0,8 mm) a pele perto do olho que estiver dentro dela.
import bpy, numpy as np
FOLGA = 0.0008
def esfera(P):
    A = np.hstack([2 * P, np.ones((len(P), 1))]); b = (P ** 2).sum(1)
    s = np.linalg.lstsq(A, b, rcond=None)[0]; c = s[:3]; r = np.sqrt(s[3] + c @ c); return c, r


esf = []
for n in ['D_olhoE', 'D_olhoD']:
    P = np.array([v.co for v in bpy.data.objects[n].data.shape_keys.key_blocks[0].data], np.float64)
    c, r = esfera(P); esf.append((c, r)); print(n, 'centro', c.round(4), 'raio mm', round(r * 1000, 1))
ro = bpy.data.objects['D_rosto']; me = ro.data
for k in me.shape_keys.key_blocks:
    a = np.empty(len(me.vertices) * 3, np.float32); k.data.foreach_get('co', a); P = a.reshape(-1, 3).astype(np.float64)
    tot = 0
    for c, r in esf:
        d = np.linalg.norm(P - c, axis=1)
        m = (d < r + FOLGA) & (P[:, 1] < c[1] - 0.25 * r) & (np.linalg.norm(P - (c + np.array([0, -r, 0])), axis=1) < 0.05)
        P[m] = c + (P[m] - c) / d[m, None] * (r + FOLGA); tot += m.sum()
    k.data.foreach_set('co', P.astype(np.float32).ravel())
    if tot: print(k.name, 'pontos empurrados', int(tot))
me.update()
print('ok')
