"""Item 04: SÓ LEITURA — objetos ativos (qualquer pai) cuja BASE está na faixa/anel removidos do Parque (região original
virada, menos as calçadas que voltam) e cuja base fica acima da grama (y > −0,05): base = menor y da malha .asset no mundo,
ou o y do Transform para .glb/.fbx. Saída: apoiados_parque.tsv (caminho, base, centro x z, tipo de malha)."""
import sys, os, re, glob, pickle, numpy as np
from shapely.geometry import Point
sys.path.insert(0, r'D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t06_t07_chao_duplo')
from cena_chao import ler_cena, ler_malha, trs
R = pickle.load(open('regioes_parque.pkl', 'rb'))
tirado = R['Piso_quarteiroes']['velho'].union(R['Calcada_interna']['velho']).difference(R['Piso_quarteiroes']['fica'].union(R['Calcada_interna']['fica']))
OX, OZ = 778.0, 354.0
U = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/'
g2p = {}
for meta in glob.glob(U + 'PipaVerse/**/*.meta', recursive=True):
    if meta.endswith(('.asset.meta', '.glb.meta', '.fbx.meta', '.FBX.meta', '.gltf.meta')):
        with open(meta, encoding='utf-8', errors='replace') as f:
            for l in f:
                if l.startswith('guid:'): g2p[l.split()[1]] = meta[:-5]; break
docs = ler_cena(U + 'PipaVerse/Cenas/ReeloCity.unity')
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
o = open('apoiados_parque.tsv', 'w', encoding='utf-8'); n = 0
for d in docs.values():
    if d['t'] != 23 or 'go' not in d: continue
    go = d['go']; tr = trg.get(go)
    if not tr: continue
    M = mundo(tr['id']); x, z = M[0, 3] - OX, M[2, 3] - OZ
    if not (-215 < x < 215 and -165 < z < 165): continue
    mf = mfg.get(go); base = M[1, 3]; tipo = 'transform'; cx, cz = x, z
    if mf and mf.get('mesh') and mf['mesh'][1] and str(g2p.get(mf['mesh'][1], '')).endswith('.asset'):
        r = ler_malha(g2p[mf['mesh'][1]], mf['mesh'][0])
        if r and len(r[1]):
            W = r[1] @ M[:3, :3].T + M[:3, 3]; base = W[:, 1].min(); tipo = 'malha'
            lo = W[W[:, 1] < base + 0.05]; cx, cz = lo[:, 0].mean() - OX, lo[:, 2].mean() - OZ
    if base < -0.05 or base > 0.30: continue
    if not tirado.buffer(0.3).contains(Point(cx, cz)): continue
    cam, at = cad(go)
    if not at: continue
    o.write('%s\t%.3f\t%.1f\t%.1f\t%s\n' % (cam, base, cx + OX, cz + OZ, tipo)); n += 1
o.close(); print('objetos apoiados na faixa/anel tirados:', n)
