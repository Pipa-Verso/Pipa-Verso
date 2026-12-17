"""Pedido 11/12 item 9 — MEDIDAS da guia da esquina da img07, lidas da malha (export do g_exportar.cs). Só observa, não julga.
Uso: python g_medir.py export.txt curva.json [export_base.txt]"""
import sys, json, numpy as np
from shapely.geometry import Polygon, LineString, Point, box
from shapely.ops import unary_union
sys.path.insert(0, __import__('os').path.dirname(__file__))
from ler import ler
M = ler(sys.argv[1]); J = json.load(open(sys.argv[2])); P = np.array(J['P']); I = J['info']; X0, Z1, Z2 = I['X0'], I['Z1'], I['Z2']
linha = LineString(P); L = linha.length
_v = {}
for s_, i_, d_ in M['Calcadas']['tris']:
    if s_ != 4: continue
    for p_ in d_:
        if p_[1] > 0.1 and linha.distance(Point(p_[0], p_[2])) < 0.002: _v[(p_[0], p_[2])] = linha.project(Point(p_[0], p_[2]))
if len(_v) > len(P) * 0.9:   # a guia nova está na malha: a linha de referência é ela mesma (float32)
    P = np.array(sorted(_v, key=_v.get)); linha = LineString(P); L = linha.length
Rp = Polygon(list(map(tuple, P)) + [(X0, Z1)])
Z = linha.buffer(0.8).intersection(box(X0, 0, 1000, 1000)).intersection(box(255, 455, 300, 500)); ZR, ZS = Z.intersection(Rp), Z.difference(Rp); F3 = linha.buffer(0.3)
def nrm(d):
    n = np.cross(d[1, :3] - d[0, :3], d[2, :3] - d[0, :3]); l = np.linalg.norm(n); return n / l if l > 1e-12 else None
GUIAS = ('Calcadas', 'Calcada_quadra_20', 'Calcada_quadra_21', 'Calcada_quadra_25')
CALC = ('Calcada_quadra_20', 'Calcada_quadra_21', 'Calcada_quadra_25', 'Calcada_q21_preenche')
out = {}
# ---- guia na faixa
faces = []
for nome in GUIAS + ('Calcada_q21_preenche',):
    for s, i, d in M[nome]['tris']:
        n = nrm(d)
        if n is None or abs(n[1]) > 0.3 or d[:, 1].min() < -0.1 or d[:, 1].max() > 0.2: continue
        c = Point(d[:, 0].mean(), d[:, 2].mean()); t = linha.project(c)
        if linha.distance(c) <= 0.6 and 0.01 < t < L - 0.01: faces.append((nome, s, M[nome]['mats'][s], d, n))
out['guia_faces'] = len(faces)
out['guia_materiais'] = sorted(set(f[2] for f in faces)); out['guia_malhas'] = sorted(set('%s/sub%d' % (f[0], f[1]) for f in faces))
vir = 0
for nome, s, mat, d, n in faces:
    c = np.array([d[:, 0].mean(), d[:, 2].mean()]) + 0.03 * np.array([n[0], n[2]]) / max(1e-9, np.hypot(n[0], n[2]))
    if not (Rp.contains(Point(*c)) or c[0] < X0): vir += 1   # x < X0 = a rua da reta
out['guia_faces_viradas'] = vir
chaves = {}
for nome, s, mat, d, n in faces:
    k = tuple(sorted(tuple(np.round(p[:3], 3)) for p in d)); chaves[k] = chaves.get(k, 0) + 1
out['guia_faces_duplicadas'] = sum(v - 1 for v in chaves.values())
# arestas de cima (y ≈ 0,15) das faces da guia
topo = []
for nome, s, mat, d, n in faces:
    a = [p for p in d if p[1] > 0.1]
    if len(a) == 2: topo.append((np.array([a[0][0], a[0][2]]), np.array([a[1][0], a[1][2]]), a[0][1], a[1][1]))
out['guia_segmento_max_m'] = max(float(np.linalg.norm(b - a)) for a, b, _, _ in topo) if topo else None
# cobertura da face ao longo da linha: amostra a cada 1 cm; coberto = alguma aresta de cima a ≤ 2 mm do ponto
segs = [LineString([tuple(a), tuple(b)]) for a, b, _, _ in topo]
from shapely.strtree import STRtree
arv = STRtree(segs); desc = 0; maior = 0; corrida = 0; alt = []
for s_ in np.arange(0.005, L, 0.01):
    q = linha.interpolate(s_); idx = arv.query(q.buffer(0.002))
    ok = [j for j in idx if segs[j].distance(q) <= 0.002]
    if ok:
        corrida = 0
        for j in ok:
            a, b, ya, yb = topo[j]; tt = segs[j].project(q) / max(segs[j].length, 1e-9); alt.append(ya + (yb - ya) * tt)
    else: desc += 1; corrida += 1; maior = max(maior, corrida)
out['face_vao_total_cm'] = desc; out['face_vao_maior_cm'] = maior
alt = np.array(alt); out['topo_guia_y_min_max'] = [float(alt.min()), float(alt.max())] if len(alt) else None
# degrau nas pontas: vértices novos × vértices da reta
pt = {}
for s, i, d in M['Calcadas']['tris']:
    if s != 4: continue
    n = nrm(d)
    if n is None: continue
    for p in d:
        for k, zt in (('S', Z1), ('N', Z2)):
            if np.hypot(p[0] - X0, p[2] - zt) < 0.01: pt.setdefault(k, []).append(p)
deg = {}
for k, l in pt.items():
    l = np.array(l); tops = l[l[:, 1] > 0.1]; bots = l[l[:, 1] < 0]
    deg[k] = dict(xz_mm=float(1000 * max(np.ptp(l[:, 0]), np.ptp(l[:, 2]))), y_topo_mm=float(1000 * np.ptp(tops[:, 1])), y_base_mm=float(1000 * np.ptp(bots[:, 1])),
                  u_mm=float(1000 * max(np.ptp(np.mod(tops[:, 6], 1.0)), 0)), n=len(l))
out['pontas'] = deg
# ---- calçada e asfalto
def topos(nomes, y):
    return [Polygon([(p[0], p[2]) for p in d]) for nome in nomes for s, i, d in M[nome]['tris'] if (nrm(d) is not None and nrm(d)[1] > 0.9 and abs(d[0, 1] - y) < 0.003)]
Uc = unary_union(topos(CALC, 0.15)); Ua = unary_union(topos(('Asfalto',), 0.02))
import shapely
def larg(g):   # maior largura (mm) = diâmetro do maior círculo que cabe na sobra
    return max([2000 * shapely.maximum_inscribed_circle(p, 1e-7).length for p in getattr(g, 'geoms', [g]) if p.geom_type == 'Polygon' and p.area > 0] or [0.0])
for nome_, g in (('calcada_vao', ZS.intersection(F3).difference(Uc)), ('calcada_sobre_rua', Uc.intersection(ZR)),
                 ('asfalto_vao', ZR.intersection(F3).difference(Ua)), ('asfalto_sobre_calcada', Ua.intersection(ZS))):
    out[nome_ + '_mm2'] = g.area * 1e6; out[nome_ + '_largura_max_mm'] = larg(g)
alt_c = [p[1] for nome in CALC for s, i, d in M[nome]['tris'] if nrm(d) is not None and nrm(d)[1] > 0.9 and Polygon([(q[0], q[2]) for q in d]).intersects(Z) for p in d]
out['calcada_topo_y_na_faixa'] = sorted(set(round(float(y), 4) for y in alt_c))
# ---- guia antiga escondida que sobrou na esquina
sob = 0
for nome in GUIAS:
    for s, i, d in M[nome]['tris']:
        n = nrm(d)
        if n is None or abs(n[1]) > 0.3 or d[:, 1].min() < -0.1 or d[:, 1].max() > 0.2: continue
        cx, cz = d[:, 0].mean(), d[:, 2].mean()
        if not (X0 + 0.02 < cx < 286.5 and 462 < cz < 498) or Rp.contains(Point(cx, cz)): continue
        if linha.distance(Point(cx, cz)) <= 0.6: continue
        h = np.array([n[0], n[2]]); h /= np.linalg.norm(h)
        amos = [(d[a_, 0] * w0 + d[b_, 0] * (1 - w0), d[a_, 2] * w0 + d[b_, 2] * (1 - w0)) for a_ in range(3) for b_ in range(3) if a_ < b_ for w0 in (0.02, 0.25, 0.5, 0.75, 0.98)]
        esc = all(Uc.contains(Point(x_ + sg * 0.05 * h[0], z_ + sg * 0.05 * h[1])) or linha.distance(Point(x_, z_)) < 0.03 for x_, z_ in amos for sg in (1, -1))
        if nome == 'Calcadas' and s == 4 and esc: sob += 1
        elif nome == 'Calcadas' and s == 4: out.setdefault('guia_velha_visivel_fora_das_curvas', []).append([round(float(d[:, 0].min()), 2), round(float(d[:, 0].max()), 2), round(float(d[:, 2].min()), 2), round(float(d[:, 2].max()), 2)])
        elif esc or True: out['emendas_entre_quadras_escondidas'] = out.get('emendas_entre_quadras_escondidas', 0) + 1
out['guia_antiga_escondida_sobrando'] = sob
out['tri_fora_da_janela'] = {k: sum(v['ntri']) - len(v['tris']) for k, v in M.items()}
if len(sys.argv) > 3:
    B = ler(sys.argv[3]); out['diff_fora_da_janela'] = {k: out['tri_fora_da_janela'][k] - (sum(v['ntri']) - len(v['tris'])) for k, v in B.items()}
print(json.dumps(out, indent=1, ensure_ascii=False))
