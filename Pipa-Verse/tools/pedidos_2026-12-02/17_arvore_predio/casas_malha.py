# Item 17 (02/12): SÓ LEITURA. Caixa de cada casa = união (no eixo da raiz da casa) das caixas das malhas dela
# (.glb: min/max do POSITION do nó de mesmo nome, glTFast x -> -x; .asset: m_LocalAABB). Testa troncos de árvores.
import pickle, re, numpy as np, struct, json, collections, os
exec(open('floresta_x.py', encoding='utf-8').read().split('# caixas:')[0])
gpath = {}
for root, ds, fs in os.walk(A + 'PipaVerse/Cenario'):
    for f in fs:
        if f.endswith('.glb.meta'):
            p = os.path.join(root, f)
            with open(p, encoding='utf-8', errors='ignore') as h: h.readline(); g = h.readline().split(':')[-1].strip()
            gpath[g] = p[:-5]
glbc = {}
def glb_nos(path):
    if path in glbc: return glbc[path]
    with open(path, 'rb') as f:
        f.read(12); L, _ = struct.unpack('<II', f.read(8)); j = json.loads(f.read(L))
    out = {}
    for n in j.get('nodes', []):
        if n.get('mesh') is None: continue
        lo = np.full(3, np.inf); hi = -lo
        for pr in j['meshes'][n['mesh']]['primitives']:
            a = j['accessors'][pr['attributes']['POSITION']]
            if 'min' in a: lo = np.minimum(lo, a['min']); hi = np.maximum(hi, a['max'])
        if np.isfinite(lo).all():
            lo2 = np.array([-hi[0], lo[1], lo[2]]); hi2 = np.array([-lo[0], hi[1], hi[2]])
            out[n.get('name')] = ((lo2 + hi2) / 2, (hi2 - lo2) / 2)
    glbc[path] = out; return out
RAIZ = re.compile(r'^(CasaNova_|Casa_G\d+$|Casa_T\d+_\d+_G\d+$|Casa_C\d+|Predio_B\d+$|Predio_Q\d+_\d+$|Predio_\d+$|Predio_Loja|Predio_Venda|Predio_Quiosque|PF_Shop_)')
grupos = collections.defaultdict(list); semab = collections.Counter()
for k, o in O.items():
    if not o['malhas'] or not ativo_cam(o['caminho']): continue
    pt = o['caminho'].split('/'); r = None
    for i, s in enumerate(pt):
        if RAIZ.match(s): r = '/'.join(pt[:i + 1]); break
    if r is None: continue
    for t, f, g in o['malhas']:
        if t != 33: continue
        ab = None
        if g in gpath:
            nos = glb_nos(gpath[g]); nome = re.sub(r' \(\d+\)$', '', o['nome'])
            ab = nos.get(nome)
        else: ab = aabb(g, f)
        if ab is None: semab[r.split('/')[-1][:20]] += 1; continue
        grupos[r].append(cantos(o['M'], ab[0], ab[1]))
porcam = {o['caminho']: o for o in O.values()}
peg = []
for r, L in grupos.items():
    P = np.vstack(L); Mr = porcam[r]['M']; Mi = np.linalg.inv(Mr)
    Q = (Mi @ np.c_[P, np.ones(len(P))].T).T[:, :3]; lo, hi = Q.min(0), Q.max(0); sc = np.linalg.norm(Mr[:3, :3], axis=0)
    peg.append((r, Mi, lo, hi, sc, P.mean(0), np.linalg.norm((hi - lo) * sc) / 2))
print('casas com caixa', len(peg), 'partes sem caixa', sum(semab.values()), semab.most_common(5))
RX = re.compile(r'(?i)(arvore|árvore|palmeira|tree)')
def raizA(cam):
    pt = cam.split('/')
    for i, p in enumerate(pt):
        if RX.search(p) and not p.startswith('Arvores_'): return '/'.join(pt[:i + 1])
alvos = [('cena', o['caminho'], o['M'][:3, 3], ativo_cam(o['caminho'])) for o in O.values() if RX.search(o['nome'] or '') and raizA(o['caminho']) == o['caminho'] and '/CasasNovas/' not in o['caminho']]
alvos += [('floresta', f'{q}:{i}', M[:3, 3], True) for q, i, M, ab in arv]
cen = np.array([p[5] for p in peg]); rr = np.array([p[6] for p in peg]); res = []
for tipo, nome, pos, at in alvos:
    for j in np.where(np.hypot(cen[:, 0] - pos[0], cen[:, 2] - pos[2]) < rr + 1)[0]:
        r, Mi, lo, hi, sc, _, _ = peg[j]; q = (Mi @ np.append(pos, 1))[:3]; m = 0.3 / sc
        if lo[0] + m[0] < q[0] < hi[0] - m[0] and lo[2] + m[2] < q[2] < hi[2] - m[2] and q[1] < hi[1]:
            borda = min(q[0] - lo[0], hi[0] - q[0], q[2] - lo[2], hi[2] - q[2])
            res.append(dict(tipo=tipo, arvore=nome, ativa=at, pos=[round(float(v), 2) for v in pos], dentro_de=r, borda_m=round(float(borda), 2),
                            casa_tam=[round(float(v), 1) for v in (hi - lo) * sc]))
for x in res: print(x)
json.dump(res, open('troncos_dentro_casas.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
