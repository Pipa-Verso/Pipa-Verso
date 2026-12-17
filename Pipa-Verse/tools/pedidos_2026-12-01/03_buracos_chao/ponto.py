"""Lista tudo (visível e colisão) que cobre um ponto (x,z): python ponto.py <sonda.pkl> x z"""
import sys, pickle, numpy as np
sys.path.insert(0, '.')
from furos import alturas
r = pickle.load(open(sys.argv[1], 'rb')); x, z = float(sys.argv[2]), float(sys.argv[3])
pts = np.array([[x, z]])
for it in r['itens']:
    i, y = alturas(it['tri'], pts, 0.3)
    if len(y):
        print('%s %-4s y=%s L%s %s | %s | %s' % ('ATIVO' if it['ativo'] else 'inat', it['kind'], ','.join('%.2f' % v for v in sorted(set(np.round(y, 2)))), it['layer'], it['cena'], it['cam'][-80:], it['malha'][-90:]))
