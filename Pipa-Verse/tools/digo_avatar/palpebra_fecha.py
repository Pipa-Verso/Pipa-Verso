# Passo C3 (v2): o olho do Digo é mais alto que o do Genies -> EYES_CLOSED não fechava.
# O movimento de piscar do próprio Genies é ESTICADO na pálpebra de cima pelo fator que falta em cada ponto do anel
# (anel de cima chega à linha do anel de baixo com 1,5 mm de sobreposição); o fator se espalha suave e volta a 1
# longe do olho (2,5 cm). No anel o encaixe é exato. Usar só sobre o estado recém-gerado (tudo.sh).
import bpy, numpy as np
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
z = np.load(D + "ajuste_fino.npz"); inv, nv = z['inv'], z['nv']
ro = bpy.data.objects['D_rosto']; me = ro.data; kb = me.shape_keys.key_blocks
idx = inv[nv[0]:]
def co(k):
    a = np.empty(len(me.vertices) * 3, np.float32); k.data.foreach_get('co', a); return a.reshape(-1, 3).astype(np.float64)
B = co(kb[0])
for lado, an, chave in [(1, z['aneisE'], 'EYES_CLOSED_L'), (-1, z['aneisD'], 'EYES_CLOSED_R')]:
    vs = np.nonzero(np.isin(idx, an))[0]
    cen = B[vs].mean(0)
    xs = B[vs, 0]; a0, a1 = B[vs[np.argmin(np.abs(xs))]], B[vs[np.argmax(np.abs(xs))]]
    def acima(p):
        t = np.clip(((p - a0) @ (a1 - a0)) / ((a1 - a0) @ (a1 - a0)), 0, 1); return p[2] - (a0 + t * (a1 - a0))[2]
    cima = np.array([v for v in vs if acima(B[v]) > 0.0005]); baixo = np.array([v for v in vs if acima(B[v]) <= 0.0005])
    F = co(kb[chave]); Dl = F - B
    L_ = F[baixo[np.argsort(np.abs(B[baixo, 0]))]]
    def ponto_linha(p):
        melhor = None
        for a_, b_ in zip(L_[:-1], L_[1:]):
            t = np.clip((p - a_) @ (b_ - a_) / max((b_ - a_) @ (b_ - a_), 1e-12), 0, 1); q = a_ + t * (b_ - a_)
            if melhor is None or np.linalg.norm(p - q) < np.linalg.norm(p - melhor): melhor = q
        return melhor
    alvo = np.array([ponto_linha(F[v]) + np.array([0, -0.0004, -0.0015]) for v in cima])
    s_i = np.array([np.clip((alvo[i] - B[v]) @ Dl[v] / max(Dl[v] @ Dl[v], 1e-12), 1.0, 3.0) for i, v in enumerate(cima)])
    print(chave, 'fator de esticar no anel', s_i.round(2))
    regiao = np.array([v for v in range(len(B)) if np.linalg.norm(B[v] - cen) < 0.04 and acima(B[v]) > -0.0005])
    d = np.linalg.norm(B[regiao][:, None] - B[cima][None], axis=2)
    w = np.exp(-(d / 0.008) ** 2) + 1e-9; s_v = (w @ s_i) / w.sum(1)
    queda = np.clip(1 - d.min(1) / 0.025, 0, 1); queda = queda * queda * (3 - 2 * queda)
    s_v = 1 + (s_v - 1) * queda
    F2 = F.copy(); F2[regiao] = B[regiao] + Dl[regiao] * s_v[:, None]
    F2[cima] = alvo
    for n_ in np.unique(idx[regiao]):
        m = idx == n_; F2[m] = F2[m].mean(0)
    kb[chave].data.foreach_set('co', F2.astype(np.float32).ravel())
    g2 = np.array([np.linalg.norm(ponto_linha(F2[v]) - F2[v]) for v in cima])
    print(chave, 'anel: distância à linha de baixo mm (sobreposição 1,5)', g2.round(2) * 1000)
me.update()
print('ok')
