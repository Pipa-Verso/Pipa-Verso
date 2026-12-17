"""Auditoria SÓ LEITURA da cena do disco: casas da Vila (Casa_G*) cujo topo visível do telhado é a TAMPA DA PAREDE
(cor da parede) a menos de 3 cm da face da laje — o 'triângulo de outra cor' / face piscando da foto do Eduardo (T2)."""
import pickle, json, re, sys, collections
import numpy as np
sys.path.insert(0, '.')
from malha import blocos, decod
d = pickle.load(open('cena.pkl', 'rb')); go, tr, mf, mc = d['go'], d['tr'], d['mf'], d['mc']
G = json.load(open('guids.json'))
go2tr = {t['go']: f for f, t in tr.items() if t['go']}
VILA = 'f0a24576993e8be4292d67d91fbdc6df'
partes = collections.defaultdict(list)   # casa -> [(nome, papel, fid, guid, dy)]
for g, i in go.items():
    m = re.match(r'^(Casa_G\d+)_(Laje|Paredes_\w+|Tijolo|Pedras|Telhado|Liso_\w+)(\.\d+)?$', i['name'])
    if not m or i['active'] != '1' or not mf.get(g): continue
    t = tr[go2tr[g]]; p = t['p']
    pai = tr.get(t['fa']);
    partes[m.group(1)].append((i['name'], m.group(2), mf[g][0], mf[g][1], p, mc.get(g)))
# carregar malhas necessárias
precisa = collections.defaultdict(set)
for c, ps in partes.items():
    for nome, papel, fid, guid, p, col in ps: precisa[guid].add(fid)
malhas = {}
for guid, fids in precisa.items():
    arq = G.get(guid)
    if not arq: continue
    for f, s in blocos(arq):
        if f in fids or (len(fids) == 1 and '4300000' in fids):
            try: malhas[(guid, '4300000' if '4300000' in fids else f)] = decod(f, s)
            except Exception as e: print('falha', arq, f, e)
def ups(V, T, dy):
    out = []
    for t in T:
        for a, b, c in t:
            P = V[[a, b, c]].copy(); P[:, 1] += dy
            n = np.cross(P[1] - P[0], P[2] - P[0]); L = np.linalg.norm(n)
            if L < 1e-6 or n[1] / L < 0.99: continue
            out.append(P)
    return out
def dentro(px, pz, P):
    (x1, z1), (x2, z2), (x3, z3) = P[:, [0, 2]]
    d1 = (px - x2) * (z1 - z2) - (x1 - x2) * (pz - z2); d2 = (px - x3) * (z2 - z3) - (x2 - x3) * (pz - z3); d3 = (px - x1) * (z3 - z1) - (x3 - x1) * (pz - z1)
    neg = (d1 < 0) | (d2 < 0) | (d3 < 0); pos = (d1 > 0) | (d2 > 0) | (d3 > 0)
    return ~(neg & pos)
res = []; EX = []
for casa, ps in sorted(partes.items(), key=lambda kv: int(kv[0][6:])):
    faces = []
    for nome, papel, fid, guid, p, col in ps:
        k = (guid, fid)
        if k not in malhas: continue
        _, V, T = malhas[k]; V = V + np.array([p[0], 0, p[2]])
        for P in ups(V, T, p[1]): faces.append((papel, P))
    lajes = [P for papel, P in faces if papel == 'Laje']
    if not lajes: continue
    L = np.vstack(lajes); x0, x1, z0, z1 = L[:, 0].min(), L[:, 0].max(), L[:, 2].min(), L[:, 2].max()
    xs, zs = np.meshgrid(np.arange(x0 + 0.05, x1, 0.1), np.arange(z0 + 0.05, z1, 0.1)); xs, zs = xs.ravel(), zs.ravel()
    topo = np.full(xs.shape, -1e9); quem = np.full(xs.shape, '', dtype=object); laje_y = np.full(xs.shape, np.nan)
    for papel, P in faces:
        y = P[:, 1].mean(); m = dentro(xs, zs, P)
        sel = m & (y > topo + 1e-4); topo[sel] = y; quem[sel] = papel
        if papel == 'Laje': laje_y[m] = np.fmax(np.nan_to_num(laje_y[m], nan=-1e9), y)
    ruim = (quem != 'Laje') & (quem != '') & ~np.isnan(laje_y) & (np.abs(topo - laje_y) < 0.03) & (np.char.startswith(quem.astype(str), 'Paredes') | (quem == 'Tijolo') | np.char.startswith(quem.astype(str), 'Liso'))
    qs = quem.astype(str); parede = np.char.startswith(qs, 'Paredes') | (qs == 'Tijolo')
    extra = parede & ~ruim
    if extra.sum()*0.01 > 1.0: EX.append((casa, round(float(extra.sum()*0.01),2), dict(collections.Counter(qs[extra])), float(np.median(topo[extra])), float(np.nanmedian(laje_y[extra])) if (~np.isnan(laje_y[extra])).any() else None, [round(float(xs[extra].mean()),2), round(float(zs[extra].mean()),2)]))
    area = ruim.sum() * 0.01
    if area > 0.05:
        q = collections.Counter(quem[ruim]); yb = np.round(np.median(topo[ruim]), 3)
        c = np.array([xs[ruim].mean(), zs[ruim].mean()])
        res.append(dict(casa=casa, area_m2=round(float(area), 2), partes=dict(q), y_tampa=float(yb), centro_xz=[round(float(c[0]), 2), round(float(c[1]), 2)],
                        laje_y=float(np.round(np.nanmedian(laje_y[ruim]), 3))))
json.dump(EX, open('auditoria_extra.json','w'), indent=1)
for e in EX: print(e)
print('casas com tampa de parede no teto:', len(res), 'de', len(partes))
