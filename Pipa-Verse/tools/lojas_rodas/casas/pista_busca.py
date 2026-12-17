# 17/10/2026 lojas_casas: procura terreno de 32x22 m (+1 m de folga = 34x24) na grade de 2 m lida do Unity (lojas_casas_grade.cs)
import os, sys, math, numpy as np
P = os.path.dirname(os.path.abspath(__file__))
CHAO_OK = ('Chao', 'Patamar', 'Piso', 'Lotes', 'Quadras_novas_lotes', 'Pracas_novas', 'Grama', 'ChaoIrregular', 'Patamares', 'Terreno', 'Canteiro')
LOJAS = {'vila': [(-59.3, 55.25), (72.53, 54.47)], 'laje_nova': [(-91.45, 271.04), (-73.5, 270.95)], 'centro': [(356.88, 343.3), (356.88, 358.1)]}
def ler(b):
    nomes = {}; G = {}
    with open(os.path.join(P, 'grade_%s.txt' % b), encoding='utf-8') as f:
        modo = 0
        for l in f:
            l = l.rstrip('\n')
            if l.startswith('#nomes'): modo = 1; continue
            if l.startswith('#grade'): modo = 2; continue
            if modo == 1: i, n = l.split('\t', 1); nomes[int(i)] = n
            elif modo == 2:
                x, z, y, nav, top, ob = l.split(); G[(int(x), int(z))] = (float(y.replace(",", ".")), int(nav), nomes[int(top)] if int(top) >= 0 else '-', nomes[int(ob)] if int(ob) >= 0 else None)
    return G
def tipo(top):
    if 'Asfalto' in top: return 'asfalto'
    if 'Calcada' in top: return 'calcada'
    if any(k in top for k in CHAO_OK): return 'chao'
    return 'outro'
def busca(b, n=6):
    G = ler(b); xs = sorted({k[0] for k in G}); zs = sorted({k[1] for k in G}); L = LOJAS[b]; mx = sum(p[0] for p in L) / 2; mz = sum(p[1] for p in L) / 2
    res = []
    for rot, (W, D) in ((0, (34, 24)), (90, (24, 34))):
        for x0 in xs:
            for z0 in zs:
                pts = [(x0 + i, z0 + k) for i in range(0, W + 1, 2) for k in range(0, D + 1, 2)]
                if any(p not in G for p in pts): continue
                ys = []; ok = True; nav = 0; cal = 0
                for p in pts:
                    y, nv, top, ob = G[p]; t = tipo(top)
                    if ob or t in ('asfalto', 'outro'): ok = False; break
                    nucleo = x0 + 1 <= p[0] <= x0 + W - 1 and z0 + 1 <= p[1] <= z0 + D - 1
                    if t == 'calcada': cal += 1
                    ys.append(y); nav += nv
                if not ok or max(ys) - min(ys) > 0.3: continue
                # rua/calçada encostada: anel de 2..6 m em volta
                viz = set()
                for d in (2, 4, 6):
                    for i in range(-d, W + d + 1, 2):
                        for k in (-d, D + d):
                            q = G.get((x0 + i, z0 + k)); viz.add(tipo(q[2])) if q else None
                    for k in range(-d, D + d + 1, 2):
                        for i in (-d, W + d):
                            q = G.get((x0 + i, z0 + k)); viz.add(tipo(q[2])) if q else None
                cx, cz = x0 + W / 2, z0 + D / 2
                dist = min(math.hypot(cx - a, cz - c) for a, c in L)
                enc = ('asfalto' in viz) or ('calcada' in viz)
                res.append(dict(cx=cx, cz=cz, rot=rot, y=float(np.mean(ys)), desn=max(ys) - min(ys), nav=nav, n=len(pts), cal=cal, enc=enc, dist=dist,
                                x0=x0, z0=z0, W=W, D=D, chao=sorted({G[p][2] for p in pts})[:6]))
    res.sort(key=lambda r: (not r['enc'], r['cal'] > 0, r['dist']))
    esc = []
    for r in res:
        if all(abs(r['cx'] - e['cx']) > 20 or abs(r['cz'] - e['cz']) > 20 for e in esc): esc.append(r)
        if len(esc) >= n: break
    return esc, len(res)
if __name__ == '__main__':
    for b in sys.argv[1:] or ['vila', 'laje_nova', 'centro']:
        esc, tot = busca(b); print('##', b, 'retângulos que passam:', tot)
        for r in esc: print('  centro (%.0f, %.2f, %.0f) rot %d desn %.2f nav %d/%d calç %d encostado %s dist lojas %.0f m chão %s' % (r['cx'], r['y'], r['cz'], r['rot'], r['desn'], r['nav'], r['n'], r['cal'], r['enc'], r['dist'], r['chao']))
