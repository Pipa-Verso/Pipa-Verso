# t09: inventário dos renderizadores da cena-fonte que tocam o platô do campinho (patamar y=3 da Vila).
# Lê a cena (pkl do ler_cena.py), o mapa de guids e as caixas (m_LocalAABB) das malhas .asset. Grava inventario.pkl.
import sys, re, os, pickle
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arvore import Arvore

SCR = sys.argv[1]
a = Arvore(SCR + '/fonte.pkl')
G = pickle.load(open(SCR + '/guids.pkl', 'rb'))
REG = (-95, 95, -25, 55)   # x0 x1 z0 z1 (platô y=3: x -85..85, z -14..43, com folga)
SAIDA = 'inventario.pkl'
if len(sys.argv) > 3: REG = tuple(float(v) for v in sys.argv[2].split(',')); SAIDA = sys.argv[3]

re_doc = re.compile(r'^--- !u!43 &(-?\d+)', re.M)
re_aabb = re.compile(r'm_LocalAABB:\s+m_Center: \{x: ([-\deE.+]+), y: ([-\deE.+]+), z: ([-\deE.+]+)\}\s+m_Extent: \{x: ([-\deE.+]+), y: ([-\deE.+]+), z: ([-\deE.+]+)\}')
cache = {}
def caixas(path):
    if path in cache: return cache[path]
    out = {}
    try:
        s = open(path, encoding='utf-8', errors='replace').read()
        pos = [(m.start(), int(m.group(1))) for m in re_doc.finditer(s)]
        for i, (p, fid) in enumerate(pos):
            fim = pos[i + 1][0] if i + 1 < len(pos) else len(s)
            m = re_aabb.search(s, p, fim)
            if m: out[fid] = tuple(float(m.group(k)) for k in range(1, 7))
    except Exception as e:
        print('erro', path, e)
    cache[path] = out
    return out

itens = []; fbx = []
for go, (fid, guid) in a.mfs.items():
    tid = a.tr_de_go.get(go)
    if tid is None: continue
    mr = a.mrs.get(go)
    if mr is None or not mr['en'] or not a.ativo(tid): continue
    path = G.get(guid, '')
    M = a.mundo(tid)
    if path.endswith('.asset'):
        cx = caixas(path).get(fid)
        if cx is None: continue
        c = np.array(cx[:3]); e = np.array(cx[3:])
        cs = np.array([[sx, sy, sz] for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]) * e + c
        w = (M[:3, :3] @ cs.T).T + M[:3, 3]
        lo, hi = w.min(0), w.max(0)
        if hi[0] < REG[0] or lo[0] > REG[1] or hi[2] < REG[2] or lo[2] > REG[3]: continue
        itens.append(dict(tid=tid, go=go, cam=a.caminho(tid), path=path, fid=fid, M=M, lo=lo, hi=hi, mats=mr['mats']))
    else:
        p = M[:3, 3]
        if REG[0] - 5 <= p[0] <= REG[1] + 5 and REG[2] - 5 <= p[2] <= REG[3] + 5:
            fbx.append(dict(tid=tid, cam=a.caminho(tid), path=path, fid=fid, M=M, pos=p))
# instâncias de prefab (posição pela modificação da raiz)
pis = []
for pid, pi in a.pis.items():
    px = {}
    for tg, gd, prop, val in pi['mods']:
        if prop.startswith('m_LocalPosition.'):
            px[prop[-1]] = float(val)
    if not px: continue
    pai = pi['pai'] or 0
    Mp = a.mundo(pai) if pai else np.eye(4)
    p = Mp[:3, :3] @ np.array([px.get('x', 0), px.get('y', 0), px.get('z', 0)]) + Mp[:3, 3]
    if REG[0] <= p[0] <= REG[1] and REG[2] <= p[2] <= REG[3]:
        pis.append(dict(pid=pid, src=G.get(pi['src'], pi['src']), pos=p, pai=a.caminho(pai) if pai else ''))
pickle.dump(dict(itens=itens, fbx=fbx, pis=pis), open(SCR + '/' + SAIDA, 'wb'))
print('renderizadores .asset na região:', len(itens), ' fbx/outros:', len(fbx), ' prefabs:', len(pis))
from collections import Counter
print(Counter(i['cam'].split('/')[1] if '/' in i['cam'] else i['cam'] for i in itens).most_common(30))
for f in fbx[:40]: print('FBX', f['cam'], os.path.basename(f['path']), f['pos'].round(1))
for p in pis[:40]: print('PREFAB', os.path.basename(p['src'] or '?'), p['pos'].round(1), p['pai'])
