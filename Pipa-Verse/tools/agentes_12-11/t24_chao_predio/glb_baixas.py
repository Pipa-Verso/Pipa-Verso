import sys, numpy as np
sys.argv, arq, lim = sys.argv[:1], sys.argv[1], float(sys.argv[2])
exec(open('glb_chao.py',encoding='utf8').read().split('for p in sys.argv')[0])
g=ler(arq); cx=caixas(g); mats=g.get('materials',[])
mn=np.min([c[1] for c in cx],0); mx=np.max([c[2] for c in cx],0); print('total',mn.round(2),mx.round(2),len(cx))
from collections import Counter
for c in sorted(cx,key=lambda c:-(c[2][0]-c[1][0])*(c[2][2]-c[1][2])):
    if c[1][1] < lim:
        d=c[2]-c[1]
        if d[0]*d[2] > 4: print(f"{c[0]} [{mats[c[3]]['name'] if c[3] is not None else '-'}] y{c[1][1]:.2f}..{c[2][1]:.2f} x{c[1][0]:.1f}..{c[2][0]:.1f} z{c[1][2]:.1f}..{c[2][2]:.1f}")
