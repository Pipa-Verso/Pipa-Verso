# Item 17 (02/12): SÓ LEITURA do disco. Copa de cada árvore (caixa no mundo das malhas dela, m_LocalAABB dos .asset) × caixa
# (BoxCollider) dos prédios grandes. Mede quanto a copa entra no prédio (em metros, no eixo do prédio).
import pickle, re, os, numpy as np, json, sys
A = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/'
d = pickle.load(open('cena_hoje.pkl', 'rb')); O = d['objs']
guid = {}
for root, ds, fs in os.walk(A + 'PipaVerse/Cenario'):
    for f in fs:
        if f.endswith('.asset.meta'):
            p = os.path.join(root, f)
            with open(p, encoding='utf-8', errors='ignore') as h: h.readline(); g = h.readline().split(':')[-1].strip()
            guid[g] = p[:-5]
cacheA = {}
def aabb(g, fid):
    p = guid.get(g)
    if not p: return None
    if p not in cacheA:
        txt = open(p, encoding='utf-8', errors='ignore').read(); dd = {}
        for m in re.finditer(r'--- !u!43 &(-?\d+)\n(.*?)(?=\n--- |\Z)', txt, re.S):
            mm = re.search(r'm_LocalAABB:\s*\n\s*m_Center: \{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+)\}\s*\n\s*m_Extent: \{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+)\}', m.group(2))
            if mm: v = [float(x) for x in mm.groups()]; dd[m.group(1)] = (np.array(v[:3]), np.array(v[3:]))
        cacheA[p] = dd
    return cacheA[p].get(fid)
def cantos(M, c, e):
    return np.array([(M @ np.array([c[0] + sx * e[0], c[1] + sy * e[1], c[2] + sz * e[2], 1]))[:3] for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)])
RX = re.compile(r'(?i)(arvore|árvore|palmeira|tree)')
def raiz(cam):
    partes = cam.split('/')
    for i, p in enumerate(partes):
        if RX.search(p) and not p.startswith('Arvores_'): return '/'.join(partes[:i + 1])
    return None
copas = {}
for k, o in O.items():
    r = raiz(o['caminho'])
    if not r: continue
    for t, f, g in o['malhas']:
        if t != 33: continue
        ab = aabb(g, f)
        if ab is None: continue
        P = cantos(o['M'], ab[0], ab[1])
        copas.setdefault(r, {'pts': [], 'ativo': True})['pts'].append(P)
ativos = {o['caminho']: o['ativo'] for o in O.values()}
def ativo_cam(cam):
    partes = cam.split('/')
    return all(ativos.get('/'.join(partes[:i + 1]), True) for i in range(len(partes)))
pred = []
for k, o in O.items():
    for col in o['cols']:
        if col[0] != 65: continue
        M = o['M']; c = col[1]; s = col[2]; sc = np.linalg.norm(M[:3, :3], axis=0)
        if s.get('x', 1) * sc[0] > 4 and s.get('z', 1) * sc[2] > 4 and s.get('y', 1) * sc[1] > 3:
            pred.append((o['caminho'], M, np.array([c.get('x', 0), c.get('y', 0), c.get('z', 0)]), np.array([s.get('x', 1), s.get('y', 1), s.get('z', 1)]) / 2, ativo_cam(o['caminho'])))
res = []
for cam, cp in copas.items():
    P = np.vstack(cp['pts'])
    for pc, M, c, e, at in pred:
        Mi = np.linalg.inv(M); sc = np.linalg.norm(M[:3, :3], axis=0)
        Q = (Mi @ np.c_[P, np.ones(len(P))].T).T[:, :3] - c
        lo, hi = Q.min(0), Q.max(0)
        # entrada (m) da caixa da copa na caixa do prédio, por eixo
        ent = [(min(hi[i], e[i]) - max(lo[i], -e[i])) * sc[i] for i in range(3)]
        if min(ent) > 0.3:
            base = (Mi @ np.append(P.mean(0) * [1, 0, 1] + [0, P[:, 1].min(), 0], 1))[:3] - c
            tronco_dentro = abs(base[0]) < e[0] and abs(base[2]) < e[2]
            res.append(dict(arvore=cam, ativa=ativo_cam(cam), predio=pc, predio_ativo=at, entra_m=[round(float(x), 2) for x in ent],
                            copa_min=[round(float(x), 1) for x in P.min(0)], copa_max=[round(float(x), 1) for x in P.max(0)], tronco_dentro=bool(tronco_dentro)))
res.sort(key=lambda r: -min(r['entra_m'][0], r['entra_m'][2]))
for r in res: print(r)
print(len(copas), 'árvores com malha', len(pred), 'prédios', len(res), 'copas entrando em prédio')
json.dump(res, open('copas_x_predios.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
