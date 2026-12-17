# -*- coding: utf-8 -*-
"""Agente TT, SO LEITURA: custo de texturas (GPU) do fecho de assets carregados por script (Resources/Addressables).
Uso: python donos_resources.py <Assets> <caminho relativo ou pasta Resources>... (reaproveita donos_texturas.py)"""
import sys, os, re
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'donos_texturas.py'), encoding='utf-8').read()
src = src.split('# ---- cena: documentos')[0]
ASSETS = sys.argv[1]; alvos = sys.argv[2:]
sys.argv = ['x', ASSETS, 'nada', 'nada']
exec(compile(src, 'donos_texturas', 'exec'))
p2g = {os.path.normcase(os.path.normpath(p)): g for g, p in g2p.items()}
glob_tex = {}
for alvo in alvos:
    base = os.path.join(ASSETS, alvo)
    arqs = [base] if os.path.isfile(base) else [os.path.join(r, f) for r, ds, fs in os.walk(base) for f in fs if not f.endswith('.meta')]
    res = {}
    for a in arqs:
        g = p2g.get(os.path.normcase(os.path.normpath(a)))
        if g: res.update(tex_de(g))
    glob_tex.update(res)
    mb = sum(b for b, _ in res.values()) / 2**20
    print('%8.1f MB %5d tex  %s (%d arquivos)' % (mb, len(res), alvo, len(arqs)))
    for k, (b, d) in sorted(res.items(), key=lambda kv: -kv[1][0])[:6]:
        print('         %5.1f MB %-26s %s' % (b / 2**20, d, k.replace(ASSETS, '')[-90:]))
print('TOTAL distinto %.1f MB' % (sum(b for b, _ in glob_tex.values()) / 2**20))
