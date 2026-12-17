# Item 17 (02/12): SÓ LEITURA. Árvores da FlorestaReelo (Cenario/ReeloCity/Floresta/arvores.bytes) × caixas de prédios/casas da cena.
import struct, numpy as np, json, re, sys
exec(open('copa.py', encoding='utf-8').read().split('RX = re.compile')[0])
MODS = [('238490b1d4f665a409c615412a2537af', '5581693157590729461'), ('6a8f404cd32f406469b3c572ec36dec3', '-3193572664483355651'),
        ('adfb2a76ad22bb94d82fb5614f0ddf2d', '4560459504070715819'), ('adfb2a76ad22bb94d82fb5614f0ddf2d', '6149512294966161410'),
        ('adfb2a76ad22bb94d82fb5614f0ddf2d', '1101838869793925487'), ('adfb2a76ad22bb94d82fb5614f0ddf2d', '-5576077467000020669'),
        ('6a8f404cd32f406469b3c572ec36dec3', '-3193572664483355651'), ('238490b1d4f665a409c615412a2537af', '5581693157590729461'),
        ('6a8f404cd32f406469b3c572ec36dec3', '4300000'), ('adfb2a76ad22bb94d82fb5614f0ddf2d', '1101838869793925487'),
        ('adfb2a76ad22bb94d82fb5614f0ddf2d', '4560459504070715819'), ('adfb2a76ad22bb94d82fb5614f0ddf2d', '-5576077467000020669')]
ativos = {o['caminho']: o['ativo'] for o in O.values()}
def ativo_cam(cam):
    pt = cam.split('/')
    return all(ativos.get('/'.join(pt[:i + 1]), True) for i in range(len(pt)))
ARQ = sys.argv[1] if len(sys.argv) > 1 else A + 'PipaVerse/Cenario/ReeloCity/Floresta/arvores.bytes'
b = open(ARQ, 'rb').read(); p = 0; arv = []
for q in range(len(MODS)):
    n, = struct.unpack_from('<i', b, p); p += 4
    M = np.frombuffer(b, np.float32, n * 16, p).reshape(n, 4, 4).astype(float); p += n * 64
    ab = aabb(*MODS[q])
    for i in range(n): arv.append((q, i, M[i], ab))
assert p == len(b), (p, len(b))
# caixas: todo BoxCollider de prédio/casa (LP_, CasasNovas, Vila/Laje: altura ≥ 2,5 m e lados ≥ 2 m), ativo
caixas = []
for k, o in O.items():
    cam = o['caminho']
    for col in o['cols']:
        if col[0] != 65: continue
        M = o['M']; c = col[1]; s = col[2]; sc = np.linalg.norm(M[:3, :3], axis=0)
        W, H, D = s.get('x', 1) * sc[0], s.get('y', 1) * sc[1], s.get('z', 1) * sc[2]
        predio = o['nome'].startswith('LP_') or '/CasasNovas/' in cam or re.search(r'(?i)casa|predio|sobrado|torre|loja|barbearia|mecanica|igreja|escola|mercado|bar_|padaria', cam)
        if predio and W > 2 and D > 2 and H > 2.5 and ativo_cam(cam):
            caixas.append((cam, M, np.array([c.get('x', 0), c.get('y', 0), c.get('z', 0)]), np.array([s.get('x', 1), s.get('y', 1), s.get('z', 1)]) / 2, sc))
print('árvores floresta', len(arv), 'caixas prédio/casa', len(caixas))
cent = np.array([(M @ np.append(c, 1))[:3] for _, M, c, e, sc in caixas]); raio = np.array([np.linalg.norm(e * sc) for _, M, c, e, sc in caixas])
res = []
for q, i, M, ab in arv:
    pos = M[:3, 3]
    perto = np.where(np.hypot(cent[:, 0] - pos[0], cent[:, 2] - pos[2]) < raio + 15)[0]
    if len(perto) == 0: continue
    P = cantos(M, ab[0], ab[1]) if ab is not None else np.array([pos - 3, pos + 3])
    for j in perto:
        cam, Mb, c, e, sc = caixas[j]; Mi = np.linalg.inv(Mb)
        qb = (Mi @ np.append(pos, 1))[:3] - c
        tronco = abs(qb[0]) < e[0] and abs(qb[2]) < e[2] and qb[1] < e[1]
        Q = (Mi @ np.c_[P, np.ones(len(P))].T).T[:, :3] - c; lo, hi = Q.min(0), Q.max(0)
        ent = [(min(hi[a], e[a]) - max(lo[a], -e[a])) * sc[a] for a in range(3)]
        if tronco or min(ent) > 0.3:
            res.append(dict(modelo=q, indice=i, pos=[round(float(v), 2) for v in pos], caixa=cam, tronco_dentro=bool(tronco),
                            entra_m=[round(float(x), 2) for x in ent], copa_m=[round(float(x), 1) for x in (P.max(0) - P.min(0))]))
json.dump(res, open('floresta_x_predios.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
import collections
print('cruzam', len(res), 'tronco dentro', sum(r['tronco_dentro'] for r in res))
print(collections.Counter('/'.join(r['caixa'].split('/')[:3]) + (' TRONCO' if r['tronco_dentro'] else '') for r in res).most_common(30))
