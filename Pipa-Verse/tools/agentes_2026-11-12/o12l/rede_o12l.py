# O12L (15/11/2026): pós-processo da rede do trânsito — nenhum carro entra em prédio/casa.
# Lê rede_trafego.json + caixas.json (colisores dos LP_* e das casas, exportados da cena por tools/ue/rs/o12l_exportar_caixas.cs).
#  1. faixa cujo carro (4,9 x 2,1 m no eixo) entra numa caixa:
#     - entra pouco (<= 0,8 m) e cabe deslocar para longe do prédio (pen + 0,35 m de folga) sem sair do asfalto e sem chegar a
#       menos de 0,4 m de um carro da faixa vizinha -> desloca só o trecho do prédio (rampas de 6 m; pontas iguais, então as
#       conversões continuam ligadas);
#     - senão -> a faixa sai (o prédio está em cima da rua: a rua fica fechada ali).
#  2. conversões que entram em prédio ou ligadas a faixas que saíram também saem; faixas que ficaram sem saída (e tinham) saem,
#     repetindo até parar.
# Uso: python rede_o12l.py <rede_trafego.json de entrada> <saída>
# Rodar de novo sempre que tools/malha/rede_trafego.py regenerar o json (ou que prédio/casa mudar de lugar).
import json, sys, math, numpy as np
from shapely.geometry import Polygon, Point, LineString
from shapely.ops import unary_union
from shapely import prepared
from shapely.strtree import STRtree
ENT, SAI = sys.argv[1], sys.argv[2]
R = json.load(open(ENT, encoding='utf-8')); C = json.load(open('caixas.json', encoding='utf-8'))
M = json.load(open('../../malha/malha.json'))
HL, HW = 2.45, 1.05


def topo(m):
    if not m or not m['t']: return []
    V = np.array(m['v']); T = np.array(m['t']); P = V[T]
    n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); ok = np.abs(n[:, 2]) > 0.5 * (np.linalg.norm(n, axis=1) + 1e-12)
    return [Polygon(t[:, :2]) for t in P[ok]]


asf = unary_union([p.buffer(0.02) for k in M if k.startswith('Asfalto') for p in topo(M[k]) if p.area > 1e-6])
asfP = prepared.prep(asf.buffer(0.15))   # 15 cm de tolerância na guia
boxes = []
for c in C:
    if not c['lig']: continue
    cy = c['c'][1]; ey = abs(c['ax'][1]) + abs(c['ay'][1]) + abs(c['az'][1])
    if cy + ey < 0.5 or cy - ey > 1.8: continue          # só o que fica na altura do carro
    hz = sorted([np.array(c[k]) for k in ('ax', 'ay', 'az')], key=lambda v: abs(v[1]))[:2]
    u = np.array([hz[0][0], hz[0][2]]); v = np.array([hz[1][0], hz[1][2]])
    if np.linalg.norm(u) < 0.05 or np.linalg.norm(v) < 0.05: continue
    p = np.array([c['c'][0], c['c'][2]])
    boxes.append((c['dono'], Polygon([p + u + v, p - u + v, p - u - v, p + u - v])))
tree = STRtree([b[1] for b in boxes])


def carro(p, t, hl=HL, hw=HW):
    n = np.array([-t[1], t[0]])
    return Polygon([p + t * hl + n * hw, p - t * hl + n * hw, p - t * hl - n * hw, p + t * hl - n * hw])


def amostras(pts):
    for k in range(len(pts) - 1):
        a = np.array(pts[k], float); b = np.array(pts[k + 1], float); L = np.linalg.norm(b - a)
        if L < 1e-3: continue
        t = (b - a) / L
        for j in range(int(L / 0.5) + 1): yield a + t * min(L, j * 0.5), t


def invasoes(pts):
    """[(dono, quanto o carro entra pelo lado do prédio, ponto, tangente, lado do prédio: +1 esquerda / -1 direita)]"""
    out = []
    for p, t in amostras(pts):
        cp = carro(p, t)
        for i in tree.query(cp):
            if not cp.intersects(boxes[i][1]): continue
            inter = cp.intersection(boxes[i][1])
            if inter.area < 1e-4: continue
            n = np.array([-t[1], t[0]])
            proj = [float(np.dot(np.array(q) - p, n)) for q in inter.exterior.coords]
            bc = np.array(boxes[i][1].centroid.coords[0]); lado = 1 if np.dot(bc - p, n) > 0 else -1
            pen = (HW - min(proj)) if lado > 0 else (max(proj) + HW)
            out.append((boxes[i][0], pen, p, t, lado))
    return out


log = []
removidas, deslocadas = set(), {}
for f in R['faixas']:
    inv = invasoes(f['pts'])
    if not inv: continue
    pen = max(x[1] for x in inv); lados = set(x[4] for x in inv); donos = sorted(set(x[0] for x in inv))
    ok = False
    if pen <= 0.8 and len(lados) == 1 and len(f['pts']) == 2:
        lado = next(iter(lados)); d = -(pen + 0.35) * lado            # para longe do prédio (n = esquerda da faixa)
        a = np.array(f['pts'][0], float); b = np.array(f['pts'][1], float); L = np.linalg.norm(b - a); t = (b - a) / L; n = np.array([-t[1], t[0]])
        ss = [float(np.dot(x[2] - a, t)) for x in inv]; s0 = max(0.0, min(ss) - HL - 0.5); s1 = min(L, max(ss) + HL + 0.5); RAMPA = min(6.0, s0 - 0.5, L - 0.5 - s1)   # rampa de 6 m (no mínimo 3 m)
        if RAMPA >= 3.0:
            sv = sorted(set([0.0, s0 - RAMPA, s0 - RAMPA * 0.5, s0, s1, s1 + RAMPA * 0.5, s1 + RAMPA, L]))

            def off(s):
                if s <= s0 - RAMPA or s >= s1 + RAMPA: return 0.0
                if s0 <= s <= s1: return 1.0
                x = (s - (s0 - RAMPA)) / RAMPA if s < s0 else (s1 + RAMPA - s) / RAMPA
                return 0.5 - 0.5 * math.cos(math.pi * x)
            novo = [[round(float(x), 3) for x in (a + t * s + n * d * off(s))] for s in sv]
            limpo = not invasoes(novo)
            noasf = all(asfP.contains(Point(q)) for p, tt in amostras(novo) for q in carro(p, tt).exterior.coords[:4])
            vizinho = True; seg = LineString(novo)
            for g in R['faixas']:
                if g['id'] == f['id']: continue
                lg = LineString(g['pts'])
                if lg.distance(seg) < 2 * HW + 0.4:
                    tg = np.array(g['pts'][-1], float) - np.array(g['pts'][0], float); tg /= max(1e-6, np.linalg.norm(tg))
                    if abs(np.dot(tg, t)) > 0.9: vizinho = False; break   # corre lado a lado perto demais
            log.append(f"faixa {f['id']}: entra {pen:.2f} m em {donos}; deslocar {d:+.2f} m (s {s0:.1f}-{s1:.1f} de {L:.1f}): sem invasão={limpo} asfalto={noasf} vizinha ok={vizinho}")
            if limpo and noasf and vizinho: f['pts'] = novo; deslocadas[f['id']] = (round(d, 2), donos); ok = True
    if not ok:
        removidas.add(f['id']); log.append(f"faixa {f['id']} ({f['classe']}) SAI: entra {pen:.2f} m em {donos}")
for c in R['conexoes']:
    c['_fora'] = False
    if invasoes(c['pts']): c['_fora'] = True; log.append(f"conversão {c['de']}->{c['para']} SAI (entra em prédio)")
tinha_saida = {f['id'] for f in R['faixas'] if any(c['de'] == f['id'] for c in R['conexoes'])}
while True:
    mud = False
    for c in R['conexoes']:
        if not c['_fora'] and (c['de'] in removidas or c['para'] in removidas): c['_fora'] = True; mud = True
    vivas = {c['de'] for c in R['conexoes'] if not c['_fora']}
    for fid in sorted(tinha_saida):
        if fid not in removidas and fid not in vivas:
            removidas.add(fid); mud = True; log.append(f"faixa {fid} SAI: ficou sem saída")
    if not mud: break
antes = (len(R['faixas']), len(R['conexoes']))
R['faixas'] = [f for f in R['faixas'] if f['id'] not in removidas]
R['conexoes'] = [{k: v for k, v in c.items() if k != '_fora'} for c in R['conexoes'] if not c['_fora']]
sem_entrada = [f['id'] for f in R['faixas'] if not any(c['para'] == f['id'] for c in R['conexoes'])]
log.append(f"faixas {antes[0]} -> {len(R['faixas'])} (saíram {len(removidas)}: {sorted(removidas)}), conversões {antes[1]} -> {len(R['conexoes'])}, deslocadas {deslocadas}; faixas sem entrada {len(sem_entrada)}")
json.dump(R, open(SAI, 'w'))
open('rede_o12l_log.txt', 'w', encoding='utf-8').write('\n'.join(log))
print('\n'.join(log))
