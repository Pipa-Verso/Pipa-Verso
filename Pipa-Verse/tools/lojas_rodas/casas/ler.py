# 17/10/2026 lojas_casas: lê os dumps do Unity (estrutura/vila_casas/casasnovas/centro_predios/ruas_tri.bin)
import re, struct, os, numpy as np
P = os.path.dirname(os.path.abspath(__file__))
def f(s): return float(s.replace(',', '.'))
def caixa(s):
    v = s.split()
    return None if v[0] == '-' else [f(x) for x in v]   # x0 x1 y0 y1 z0 z1
def vila():
    G = {}
    for l in open(os.path.join(P, 'vila_casas.txt'), encoding='utf-8'):
        c = l.rstrip('\n').split('|'); m = re.match(r'(?:Toldo_|Ramal_)?(Casa_G\d+)', c[0])
        if not m: continue
        b = caixa(c[3]);
        if not b: continue
        k = m.group(1); tipo = 'toldo' if c[0].startswith('Toldo') else 'ramal' if c[0].startswith('Ramal') else 'casa'
        g = G.setdefault(k, {'pecas': [], 'b': None})
        g['pecas'].append((c[0], b, tipo, c[2] == '1'))
        if tipo == 'casa':
            g['b'] = b if g['b'] is None else [min(g['b'][0], b[0]), max(g['b'][1], b[1]), min(g['b'][2], b[2]), max(g['b'][3], b[3]), min(g['b'][4], b[4]), max(g['b'][5], b[5])]
    return {k: v for k, v in G.items() if v['b']}
def casasnovas():
    R = []
    for l in open(os.path.join(P, 'casasnovas.txt'), encoding='utf-8'):
        c = l.rstrip('\n').split('|')
        b = caixa(c[4]);
        if not b: continue
        R.append({'grupo': c[0], 'nome': c[1], 'n': int(c[2]), 'ativo': c[3] == '1', 'b': b, 'pos': [f(x) for x in c[5].split()], 'roty': f(c[6]), 'netos': c[7].split(',')})
    return R
def centro():
    R = []; cur = None
    for l in open(os.path.join(P, 'centro_predios.txt'), encoding='utf-8'):
        l = l.rstrip('\n')
        if l.startswith('## '):
            c = l[3:].split('|'); cur = {'nome': c[0], 'ativo': c[1] == '1', 'b': caixa(c[2]), 'roty': f(c[3]), 'filhos': []}; R.append(cur)
        else:
            c = l.strip().split('|'); cur['filhos'].append((c[0], int(c[1]), c[2] == '1', caixa(c[3])))
    return R
def ruas():
    d = open(os.path.join(P, 'ruas_tri.bin'), 'rb').read(); n = len(d) // 29
    a = np.frombuffer(d, dtype=np.dtype([('c', 'u1'), ('v', '<f4', 6), ('y', '<f4')]), count=n)
    return a
