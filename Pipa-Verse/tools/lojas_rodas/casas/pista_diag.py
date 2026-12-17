# 17/10/2026 lojas_casas: retângulos 34x24 com menos violações (para ver o que teria de sair)
import sys, math, collections
from pista_busca import ler, tipo, LOJAS
def diag(b, maxdist=200, n=8, reg=None):
    G = ler(b); xs = sorted({k[0] for k in G}); zs = sorted({k[1] for k in G}); L = LOJAS[b]; R = []
    for rot, (W, D) in ((0, (34, 24)), (90, (24, 34))):
        for x0 in xs:
            for z0 in zs:
                cx, cz = x0 + W / 2, z0 + D / 2
                if reg and not (reg[0] <= cx <= reg[1] and reg[2] <= cz <= reg[3]): continue
                dist = min(math.hypot(cx - a, cz - c) for a, c in L)
                if dist > maxdist: continue
                pts = [(x0 + i, z0 + k) for i in range(0, W + 1, 2) for k in range(0, D + 1, 2)]
                if any(p not in G for p in pts): continue
                obs = collections.Counter(); asf = 0; ys = []; cal = 0; nav = 0
                for p in pts:
                    y, nv, top, ob = G[p]; t = tipo(top); ys.append(y); nav += nv
                    if ob: obs[ob.split('/')[-1] if '/../' in ob else ob] += 1
                    elif t == 'outro': obs['topo:' + top.split('/')[-1]] += 1
                    if t == 'asfalto': asf += 1
                    if t == 'calcada': cal += 1
                desn = max(ys) - min(ys)
                custo = sum(obs.values()) * 3 + asf * 5 + (max(0, desn - 0.3) * 40)
                R.append((custo, dist, cx, cz, rot, sum(ys) / len(ys), desn, asf, cal, nav, obs, x0, z0, W, D))
    R.sort(key=lambda r: (r[0], r[1])); esc = []
    for r in R:
        if all(abs(r[2] - e[2]) > 16 or abs(r[3] - e[3]) > 16 for e in esc): esc.append(r)
        if len(esc) >= n: break
    for r in esc:
        print('  custo %.0f dist %.0f centro (%.0f, %.2f, %.0f) rot %d desn %.2f asf %d calç %d nav %d/234 obst %s' % (r[0], r[1], r[2], r[5], r[3], r[4], r[6], r[7], r[8], r[9], dict(r[10].most_common(8))))
    return esc
if __name__ == '__main__':
    b = sys.argv[1]; md = float(sys.argv[2]) if len(sys.argv) > 2 else 200
    reg = tuple(map(float, sys.argv[3].split(','))) if len(sys.argv) > 3 else None
    diag(b, md, reg=reg)
