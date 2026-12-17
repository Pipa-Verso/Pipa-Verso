# O12L: varre todas as faixas e conversões do trânsito (rede_trafego.json) contra as caixas dos colisores dos prédios LP_ e das casas.
# Carro = retângulo 4,9 x 2,1 m (meia 2,45 x 1,05) no eixo da faixa, orientado pela tangente, de 0,5 em 0,5 m.
import json, math, sys, numpy as np
from collections import defaultdict
REDE = sys.argv[1] if len(sys.argv) > 1 else '../../../PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json'
R = json.load(open(REDE, encoding='utf-8'))
C = json.load(open('caixas.json', encoding='utf-8'))
HL, HW, FOLGA = 2.45, 1.05, float(sys.argv[2]) if len(sys.argv) > 2 else 0.0
boxes = []
for c in C:
    if not c['lig']: continue
    cy = c['c'][1]; ey = abs(c['ax'][1]) + abs(c['ay'][1]) + abs(c['az'][1])
    if cy + ey < 0.5 or cy - ey > 1.8: continue          # só o que fica na altura do carro (piso/telhado fora)
    # eixo 2D: os dois eixos mais horizontais
    ax = [np.array([v[0], v[2]]) for v in (c['ax'], c['ay'], c['az'])]
    ax.sort(key=lambda v: -np.linalg.norm(v)); 
    hv = [np.array(c[k]) for k in ('ax', 'ay', 'az')]
    hz = sorted(hv, key=lambda v: abs(v[1]))[:2]        # os dois menos verticais
    u = np.array([hz[0][0], hz[0][2]]); v = np.array([hz[1][0], hz[1][2]])
    eu, ev = np.linalg.norm(u), np.linalg.norm(v)
    if eu < 0.05 or ev < 0.05: continue
    boxes.append((c['dono'], c['tipo'], c['col'], np.array([c['c'][0], c['c'][2]]), u / eu, eu, v / ev, ev))
cent = np.array([b[3] for b in boxes]); rad = np.array([math.hypot(b[5], b[7]) for b in boxes])
def sep(P, Q):
    # SAT entre dois retângulos dados por 4 cantos cada; devolve a penetração mínima (>0 = sobrepõe)
    best = 1e9
    for poly in (P, Q):
        for i in range(4):
            e = poly[(i + 1) % 4] - poly[i]; n = np.array([-e[1], e[0]]); n /= np.linalg.norm(n)
            a = P @ n; b = Q @ n
            o = min(a.max(), b.max()) - max(a.min(), b.min())
            best = min(best, o)
    return best
def ret(c, u, eu, v, ev):
    return np.array([c + u * eu + v * ev, c - u * eu + v * ev, c - u * eu - v * ev, c + u * eu - v * ev])
achados = {}
def varrer(pts, chave):
    for k in range(len(pts) - 1):
        a = np.array(pts[k]); b = np.array(pts[k + 1]); L = np.linalg.norm(b - a)
        if L < 1e-3: continue
        t = (b - a) / L; nrm = np.array([-t[1], t[0]])
        for j in range(int(L / 0.5) + 1):
            p = a + (b - a) * min(1, j * 0.5 / L)
            near = np.where(np.abs(cent - p).max(axis=1) < rad + 3.5)[0]
            if len(near) == 0: continue
            car = ret(p, t, HL + FOLGA, nrm, HW + FOLGA)
            for i in near:
                bx = boxes[i]; q = ret(bx[3], bx[4], bx[5], bx[6], bx[7])
                s = sep(car, q)
                if s > 0:
                    kk = (chave, bx[0])
                    if s > achados.get(kk, (0,))[0]: achados[kk] = (round(s, 2), round(float(p[0]), 2), round(float(p[1]), 2), bx[2], bx[1])
for f in R['faixas']: varrer(f['pts'], ('faixa', f['id']))
for i, c in enumerate(R['conexoes']): varrer(c['pts'], ('conexao', i))
res = sorted(achados.items(), key=lambda kv: -kv[1][0])
for k, v in res: print(k, v)
print('TOTAL', len(res), 'caixas', len(boxes))
json.dump([[k[0][0], k[0][1], k[1]] + list(v) for k, v in res], open('varre_saida.json', 'w'), ensure_ascii=False)
