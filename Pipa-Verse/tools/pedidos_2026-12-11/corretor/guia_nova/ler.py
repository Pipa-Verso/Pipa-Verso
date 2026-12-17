"""Leitura do export do g_exportar.cs (pedido 11/12 item 9, guia nova)."""
import numpy as np
def ler(arq):
    M = {}; cur = None
    for l in open(arq, encoding='utf-8'):
        c = l.rstrip('\n').split('|')
        if c[0] == 'M':
            cur = c[1].split('/')[-1]
            M[cur] = dict(caminho=c[1], asset=c[2], nv=int(c[3]), ntri=[int(x) for x in c[4].split(',')], usos=int(c[5]), mats=c[9].split(','), tris=[])
        else:
            d = np.array([[float(x) for x in c[k].split(',')] for k in (3, 4, 5)])
            M[cur]['tris'].append((int(c[1]), int(c[2]), d))   # d: 3×8 = x,y,z,nx,ny,nz,u,v
    return M
