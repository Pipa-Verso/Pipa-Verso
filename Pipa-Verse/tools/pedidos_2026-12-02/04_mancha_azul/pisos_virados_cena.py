"""Item 04: SÓ LEITURA — para os renderers ATIVOS da cena fonte que usam as malhas dadas (guid), por objeto: área horizontal
para cima / para baixo em coordenadas do MUNDO, faixa de y e materiais. Piso invertido = só face para baixo perto do chão.
Uso: python pisos_virados_cena.py <cena> <saida> guid1,guid2,..."""
import sys, os, re, glob, numpy as np
sys.path.insert(0, r'D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t06_t07_chao_duplo')
from cena_chao import ler_cena, ler_malha, trs
cena, saida, alvos = sys.argv[1], sys.argv[2], set(sys.argv[3].split(','))
R = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/'
g2p, mats = {}, {}
for meta in glob.glob(R + 'PipaVerse/**/*.meta', recursive=True):
    if not (meta.endswith('.asset.meta') or meta.endswith('.mat.meta')): continue
    with open(meta, encoding='utf-8', errors='replace') as f:
        for l in f:
            if l.startswith('guid:'):
                (mats if meta.endswith('.mat.meta') else g2p)[l.split()[1]] = meta[:-5]; break
docs = ler_cena(cena)
trg = {d['go']: d for d in docs.values() if d['t'] == 4 and 'go' in d}
mfg = {d['go']: d for d in docs.values() if d['t'] == 33 and 'go' in d}
wc = {}
def mundo(tid):
    if tid in wc: return wc[tid]
    t = docs[tid]; M = trs(t); f = t.get('father')
    if f and f != '0' and f in docs and docs[f]['t'] == 4: M = mundo(f) @ M
    wc[tid] = M; return M
def cad(go):
    n = []; at = True
    while go and go in docs:
        n.append(docs[go].get('name', '?')); at = at and docs[go].get('ativo') is not False
        t = trg.get(go)
        if not t or t.get('father') in (None, '0'): break
        go = docs.get(t['father'], {}).get('go')
    return '/'.join(reversed(n)), at
o = open(saida, 'w', encoding='utf-8')
for d in docs.values():
    if d['t'] != 23 or 'go' not in d: continue
    mf = mfg.get(d['go'])
    if not mf or not mf.get('mesh') or mf['mesh'][1] not in alvos: continue
    cam, at = cad(d['go'])
    if not at or d.get('hab') is False: continue
    r = ler_malha(g2p[mf['mesh'][1]], mf['mesh'][0])
    if not r: continue
    nome, P, subs = r; M = mundo(trg[d['go']]['id']); W = P @ M[:3, :3].T + M[:3, 3]; det = np.linalg.det(M[:3, :3])
    for si, t in enumerate(subs):
        if not len(t): continue
        a, b, c = W[t[:, 0]], W[t[:, 1]], W[t[:, 2]]; g = np.cross(b - a, c - a) * (1 if det > 0 else -1); L = np.linalg.norm(g, axis=1)
        h = np.abs(g[:, 1]) > 0.9 * L; up = h & (g[:, 1] > 0); dn = h & (g[:, 1] < 0)
        if not h.any(): continue
        mg = d['mats'][si] if si < len(d['mats']) else '?'
        o.write('%s | %s sub%d | mat %s | cima %.0f m2 baixo %.0f m2 | y(baixo) %.2f..%.2f\n' % (cam, nome, si, os.path.basename(mats.get(mg, mg)), (L[up] / 2).sum(), (L[dn] / 2).sum(),
                (a[dn, 1].min() if dn.any() else 0), (a[dn, 1].max() if dn.any() else 0)))
o.close()
