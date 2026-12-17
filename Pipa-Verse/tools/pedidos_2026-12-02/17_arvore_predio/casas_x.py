# Item 17 (02/12): SÓ LEITURA. Pegada de cada casa/prédio = caixa (no eixo da raiz) que junta os BoxColliders dela.
# Testa o TRONCO das árvores da cena (nomeadas) e da FlorestaReelo dentro da pegada (encolhida 0,3 m).
import pickle, re, numpy as np, struct, json, collections
exec(open('floresta_x.py', encoding='utf-8').read().split('# caixas:')[0])
RAIZ = re.compile(r'^(CasaNova_|Casa_[A-Z]?\d|Casa_T\d|Predio_|LP_|PF_Shop|Torre_T)')
grupos = {}
for k, o in O.items():
    if not o['cols'] or not ativo_cam(o['caminho']): continue
    pt = o['caminho'].split('/'); r = None
    for i, s in enumerate(pt):
        if RAIZ.match(s): r = '/'.join(pt[:i + 1]); break
    if r is None: continue
    for col in o['cols']:
        if col[0] != 65: continue
        c = col[1]; s = col[2]; ce = np.array([c.get('x', 0), c.get('y', 0), c.get('z', 0)]); e = np.array([s.get('x', 1), s.get('y', 1), s.get('z', 1)]) / 2
        grupos.setdefault(r, []).append(cantos(o['M'], ce, e))
porcam = {o['caminho']: o for o in O.values()}
peg = []
for r, L in grupos.items():
    P = np.vstack(L); Mr = porcam[r]['M'] if r in porcam else np.eye(4); Mi = np.linalg.inv(Mr)
    Q = (Mi @ np.c_[P, np.ones(len(P))].T).T[:, :3]; lo, hi = Q.min(0), Q.max(0)
    sc = np.linalg.norm(Mr[:3, :3], axis=0); tam = (hi - lo) * sc
    if tam[0] < 2 or tam[2] < 2 or tam[1] < 2.2: continue
    peg.append((r, Mi, lo, hi, sc, P.mean(0), np.linalg.norm(tam) / 2))
print('pegadas', len(peg))
# árvores da cena (raiz nomeada) e da floresta
RX = re.compile(r'(?i)(arvore|árvore|palmeira|tree)')
def raizA(cam):
    pt = cam.split('/')
    for i, p in enumerate(pt):
        if RX.search(p) and not p.startswith('Arvores_'): return '/'.join(pt[:i + 1])
alvos = []
for k, o in O.items():
    if RX.search(o['nome'] or '') and raizA(o['caminho']) == o['caminho']: alvos.append(('cena', o['caminho'], o['M'][:3, 3], ativo_cam(o['caminho'])))
for q, i, M, ab in arv: alvos.append(('floresta', f'{q}:{i}', M[:3, 3], True))
cen = np.array([p[5] for p in peg]); rr = np.array([p[6] for p in peg])
res = []
for tipo, nome, pos, at in alvos:
    for j in np.where(np.hypot(cen[:, 0] - pos[0], cen[:, 2] - pos[2]) < rr + 1)[0]:
        r, Mi, lo, hi, sc, _, _ = peg[j]; q = (Mi @ np.append(pos, 1))[:3]
        m = 0.3 / sc
        if lo[0] + m[0] < q[0] < hi[0] - m[0] and lo[2] + m[2] < q[2] < hi[2] - m[2] and q[1] < hi[1]:
            res.append(dict(tipo=tipo, arvore=nome, ativa=at, pos=[round(float(v), 2) for v in pos], dentro_de=r))
for x in res: print(x)
print(collections.Counter((x['tipo'], x['dentro_de']) for x in res))
json.dump(res, open('troncos_dentro.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
