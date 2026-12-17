# 17/10/2026 lojas_casas: tudo que tem caixa (lido do Unity) dentro da faixa da calçada em frente a cada candidato
import ler, os, re
def caixas_estrutura():
    R = []; grupo = ''
    for l in open(os.path.join(ler.P, 'estrutura.txt'), encoding='utf-8'):
        if l.startswith('###'): grupo = l.split()[1]; continue
        c = l.rstrip('\n').split('|'); b = ler.caixa(c[3])
        if b and (b[1] - b[0]) < 40 and (b[5] - b[4]) < 40: R.append((grupo + '/' + c[0], b))
    for l in open(os.path.join(ler.P, 'vila_casas.txt'), encoding='utf-8'):
        c = l.rstrip('\n').split('|'); b = ler.caixa(c[3])
        if b: R.append(('Vila_Casas/' + c[0], b))
    for c in ler.casasnovas(): R.append((c['grupo'] + '/' + c['nome'], c['b']))
    for p in ler.centro():
        for f in p['filhos']:
            if f[3]: R.append((p['nome'] + '/' + f[0], f[3]))
    return R
def faixa(x, z, nx, nz, larg=10.0, d0=-0.3, d1=4.0):
    tx, tz = -nz, nx; pts = [(x + nx * d + tx * s, z + nz * d + tz * s) for d in (d0, d1) for s in (-larg / 2, larg / 2)]
    return min(p[0] for p in pts), max(p[0] for p in pts), min(p[1] for p in pts), max(p[1] for p in pts)
if __name__ == '__main__':
    import sys
    R = caixas_estrutura()
    C_ = [("Vila G130", 60.75, 55.1, 0, 1, 'G130'), ("Vila G123", 72.6, 54.5, 0, 1, 'G123'), ("LN 0653", -91.45, 271.04, 0, -1, '0653'), ("LN 0655", -73.5, 270.95, 0, -1, '0655'),
          ("LN 0579 bikes", 49.0, 271.0, 0, -1, '0579'), ("LN 0579 skate", 59.5, 271.0, 0, -1, '0579'),
          ("C Q15_044 bikes", 356.88, 343.5, 1, 0, 'Q15_044'), ("C Q15_044 skate", 356.88, 358.0, 1, 0, 'Q15_044'), ("C Q21_046", 356.88, 463.2, 1, 0, 'Q21_046'), ("C Q21_048", 356.88, 508.4, 1, 0, 'Q21_048')]
    for n, x, z, nx, nz, proprio in C_:
        x0, x1, z0, z1 = faixa(x, z, nx, nz)
        print('## %s faixa x %.1f..%.1f z %.1f..%.1f' % (n, x0, x1, z0, z1))
        for nome, b in R:
            if b[1] < x0 or b[0] > x1 or b[5] < z0 or b[4] > z1: continue
            print('   %-70s x %.2f..%.2f y %.2f..%.2f z %.2f..%.2f' % ((nome[:70],) + tuple(b)))
