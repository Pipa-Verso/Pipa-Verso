"""Item 04 (02/12): IDENTIFICAÇÃO (não é prova). Dado pontos (x,z) do mundo tirados da foto aérea do mapa
(Resources/Mapa/foto_aerea.png, onde a faixa azul aparece), lista toda malha .asset de renderer ATIVO da ReeloCity.unity com
triângulo virado para cima cobrindo o ponto: caminho, submalha, material (guid), y. Uso: python onde_azul.py <cena> <saida>"""
import re, sys, glob, os, numpy as np
sys.path.insert(0, r'D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t06_t07_chao_duplo')
from cena_chao import ler_cena, ler_malha, trs
cena, saida = sys.argv[1], sys.argv[2]
FILTRO = sys.argv[3].split(',') if len(sys.argv) > 3 else None
RAIZ = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/'
esc = 2048 / 1265.0
px = [(400, 895), (110, 950), (160, 1320), (700, 890), (300, 1300), (630, 1310), (700, 1100), (100, 1100)]
pts = [(-(x / esc - 1030), y / esc - 330) for x, y in px]
if os.environ.get('PONTOS'): pts = [tuple(map(float, q.split(':'))) for q in os.environ['PONTOS'].split(',')]
g2p = {}
for meta in glob.glob(RAIZ + 'Assets/**/*.asset.meta', recursive=True):
    with open(meta, encoding='utf-8', errors='replace') as f:
        for l in f:
            if l.startswith('guid:'): g2p[l.split()[1]] = meta[:-5]; break
mats = {}
for meta in glob.glob(RAIZ + 'Assets/**/*.mat.meta', recursive=True):
    with open(meta, encoding='utf-8', errors='replace') as f:
        for l in f:
            if l.startswith('guid:'): mats[l.split()[1]] = os.path.basename(meta[:-9]); break
docs = ler_cena(cena)
tr_by_go = {d['go']: d for d in docs.values() if d['t'] == 4 and 'go' in d}
mf_by_go = {d['go']: d for d in docs.values() if d['t'] == 33 and 'go' in d}
wc = {}
def mundo(tid):
    if tid in wc: return wc[tid]
    t = docs[tid]; M = trs(t); f = t.get('father')
    if f and f != '0' and f in docs and docs[f]['t'] == 4: M = mundo(f) @ M
    wc[tid] = M; return M
def cadeia(go):
    nomes = []; at = True
    while go and go in docs:
        nomes.append(docs[go].get('name', '?')); at = at and docs[go].get('ativo') is not False
        t = tr_by_go.get(go)
        if not t or t.get('father') in (None, '0'): break
        go = docs.get(t['father'], {}).get('go')
    return '/'.join(reversed(nomes)), at
out = open(saida, 'w', encoding='utf-8')
out.write('pontos: %s\n' % ['(%.1f, %.1f)' % p for p in pts])
P2 = np.array(pts)
for d in docs.values():
    if d['t'] != 23 or 'go' not in d or d.get('stripped'): continue
    go = d['go']; mf = mf_by_go.get(go)
    if not mf or not mf.get('mesh') or not mf['mesh'][1]: continue
    mp = g2p.get(mf['mesh'][1])
    if not mp: continue
    cam0, _ = cadeia(go)
    if FILTRO and not any(f in cam0 for f in FILTRO): continue
    tr = tr_by_go.get(go)
    if tr is None: continue
    try: r = ler_malha(mp, mf['mesh'][0])
    except Exception: continue
    if r is None: continue
    nome, pos, subs = r
    M = mundo(tr['id']); W = pos @ M[:3, :3].T + M[:3, 3]
    if len(W) == 0: continue
    lo, hi = W[:, [0, 2]].min(0), W[:, [0, 2]].max(0)
    dentro = [i for i, p in enumerate(pts) if lo[0] <= p[0] <= hi[0] and lo[1] <= p[1] <= hi[1]]
    if not dentro: continue
    cam, at = cadeia(go)
    for si, tris in enumerate(subs):
        if len(tris) == 0: continue
        a, b, c = W[tris[:, 0]], W[tris[:, 1]], W[tris[:, 2]]
        for i in dentro:
            p = np.array(pts[i])
            def s(u, v): return (u[:, 0] - p[0]) * (v[:, 2] - p[1]) - (u[:, 2] - p[1]) * (v[:, 0] - p[0])
            s1, s2, s3 = s(a, b), s(b, c), s(c, a)
            hit = ((s1 >= 0) & (s2 >= 0) & (s3 >= 0)) | ((s1 <= 0) & (s2 <= 0) & (s3 <= 0))
            area = np.abs(s1 + s2 + s3) > 1e-6
            k = np.nonzero(hit & area)[0]
            if len(k):
                ys = (a[k, 1] + b[k, 1] + c[k, 1]) / 3
                mg = d.get('mats', [])
                mat = mats.get(mg[si], mg[si]) if si < len(mg) else '?'
                out.flush(); out.write('pt%d | %s | ativo=%s | sub%d mat %s | y %.3f | malha %s\n' % (i, cam, at, si, mat, ys.max(), os.path.basename(mp)))
out.close()
