# -*- coding: utf-8 -*-
"""Agente TT, SO LEITURA: para cada .glb referenciado pela cena, por qual classe de componente e de qual raiz.
Uso: python refs_glb_cena.py <Assets> <cena.unity>"""
import os, re, sys, collections
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'donos_texturas.py'), encoding='utf-8').read()
ASSETS, CENA = sys.argv[1], sys.argv[2]
sys.argv = ['x', ASSETS, CENA, os.devnull]
pre, resto = src.split('# ---- cena: documentos')
exec(compile(pre, 'dt', 'exec'))
cena_src = resto.split('fontes = []')[0]
exec(compile(cena_src, 'dt2', 'exec'))
CL = {'23': 'MeshRenderer', '137': 'SkinnedMeshRenderer', '33': 'MeshFilter', '64': 'MeshCollider', '114': 'Script', '1001': 'PrefabInstance'}
txt = open(CENA, 'rb').read(); docs = re.split(rb'\n--- !u!', txt)
glb = {g: p for g, p in g2p.items() if p.lower().endswith('.glb')}
custo_glb = {}
uso = collections.defaultdict(collections.Counter); raizes = collections.defaultdict(collections.Counter)
for d in docs[1:]:
    cab, _, corpo = d.partition(b'\n'); m = re.match(rb'(\d+) &(-?\d+)', cab)
    if not m: continue
    cls, fid = m.group(1).decode(), m.group(2).decode()
    gs = {x.decode() for x in RE_GUID.findall(corpo)} & glb.keys()
    if not gs: continue
    raiz = '?'
    go = comp_go.get(fid)
    tr = tr_go.get(go) if go else (pi_pai.get(fid) if cls == '1001' else None)
    if tr: c = raiz_de_tr(tr); raiz = '/'.join(c[:2]) if c else '?'
    for g in gs: uso[g][CL.get(cls, 'cls' + cls)] += 1; raizes[g][raiz] += 1
lin = []
for g, u in uso.items():
    if g not in custo_glb: custo_glb[g] = sum(b for _, b, _ in texturas_glb(glb[g])) / 2**20
    lin.append((custo_glb[g], g))
lin.sort(reverse=True)
tot = 0; tot_rend = 0
for mb, g in lin[:25]:
    u = uso[g]; tot += mb; tot_rend += mb if (u['MeshRenderer'] or u['SkinnedMeshRenderer'] or u['PrefabInstance']) else 0
    print('%6.1f MB %s\n          usos %s\n          raizes %s' % (mb, glb[g].replace(ASSETS, ''), dict(u), dict(raizes[g].most_common(3))))
print('top25: %.0f MB; dos quais com renderer/prefab (textura carregada com certeza): %.0f MB' % (tot, tot_rend))
print('todos glb da cena: %.0f MB; com renderer/prefab: %.0f MB' % (sum(mb for mb, g in lin),
      sum(mb for mb, g in lin if uso[g]['MeshRenderer'] or uso[g]['SkinnedMeshRenderer'] or uso[g]['PrefabInstance'])))
