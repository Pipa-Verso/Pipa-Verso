# Item 17 (02/12): SÓ LEITURA da ReeloCity.unity do disco (cena_hoje.pkl): árvores/palmeiras × caixa (BoxCollider) dos prédios LP_.
import pickle, re, numpy as np, json, sys
d = pickle.load(open('cena_hoje.pkl', 'rb')); O = d['objs']
RX = re.compile(r'(?i)(arvore|árvore|palmeira|tree)')
# filho -> pai via caminho
porcam = {}
for k, o in O.items(): porcam.setdefault(o['caminho'], []).append(k)
def raiz_arvore(o):
    partes = o['caminho'].split('/')
    # a raiz é o PRIMEIRO segmento do caminho que é nome de árvore
    for i, p in enumerate(partes):
        if RX.search(p) and not p.startswith('Arvores_') and p not in ('ModelosCenario',): return '/'.join(partes[:i + 1])
    return None
arv = {}
for k, o in O.items():
    if not RX.search(o['nome'] or ''): continue
    r = raiz_arvore(o)
    if r and r == o['caminho']: arv[r] = o
# prédios: BoxCollider grande
pred = []
for k, o in O.items():
    for col in o['cols']:
        if col[0] != 65: continue
        M = o['M']; c = col[1]; s = col[2]
        sc = np.linalg.norm(M[:3, :3], axis=0)
        if s.get('x', 1) * sc[0] > 4 and s.get('z', 1) * sc[2] > 4 and s.get('y', 1) * sc[1] > 3:
            pred.append((o['caminho'], M, np.array([c.get('x', 0), c.get('y', 0), c.get('z', 0)]), np.array([s.get('x', 1), s.get('y', 1), s.get('z', 1)]) / 2, o['ativo']))
res = []
for cam, o in arv.items():
    p = o['M'][:3, 3]
    for pc, M, c, e, at in pred:
        Mi = np.linalg.inv(M); q = (Mi @ np.append(p, 1))[:3] - c
        sc = np.linalg.norm(M[:3, :3], axis=0)
        # distância horizontal (m, no mundo) da base da árvore até a borda da caixa: negativa = dentro
        dx = (abs(q[0]) - e[0]) * sc[0]; dz = (abs(q[2]) - e[2]) * sc[2]
        dist = max(dx, dz) if (dx > 0 or dz > 0) == False else float(np.hypot(max(dx, 0), max(dz, 0)))
        if dx <= 0 and dz <= 0: dist = max(dx, dz)
        if dist < float(sys.argv[1]) if len(sys.argv) > 1 else 3.0:
            res.append(dict(arvore=cam, ativo=o['ativo'], pos=[round(float(v), 2) for v in p], predio=pc, dist_borda_m=round(float(dist), 2)))
res.sort(key=lambda r: r['dist_borda_m'])
for r in res: print(r)
print(len(arv), 'árvores (raízes)', len(pred), 'prédios', len(res), 'perto/dentro')
json.dump(res, open('arvores_x_predios.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
