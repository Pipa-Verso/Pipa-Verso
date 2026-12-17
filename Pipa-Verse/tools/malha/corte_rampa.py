# Corte da Rampa Direita no Patamar_Medio da Laje Nova (07/10/2026). A ligação interna Rampa_Direita (internas.py) desce do
# pátio (cota 6,28) até a Rua do Muro (0,28) por dentro do bloco do Patamar_Medio, mas o bloco nunca foi aberto: a rampa
# ficava dentro do muro de tijolo. Aqui, como num corte de verdade em terreno de arrimo:
#   - o piso do patamar (y 6,25) perde a área do corredor da rampa (pista + calçadas);
#   - os muros externos do bloco perdem só o trecho ACIMA da pista onde a rampa sai (abaixo dela o muro fica: nada de vão);
#   - muros de arrimo novos nas duas bordas do corredor, do nível da calçada da rampa até o piso do patamar (LN_muro);
#   - mureta de proteção (1,0 m x 0,20 m) por cima, do lado do patamar (ninguém cai 5 m).
# Entrada: unity/patamar.bin (patamar_dump.cs) e unity/rampa_corredor.bin. Saída: unity/patamar_cortado.bin
# (nv, nsub; x y z u v por vértice; triângulos por submalha: 0 = LN_piso, 1 = LN_muro).
import struct, os, math, numpy as np
import mapbox_earcut as earcut
from shapely.geometry import Polygon, Point, LineString, MultiPolygon
from shapely.ops import unary_union
from shapely.strtree import STRtree
U = os.path.join(os.path.dirname(os.path.abspath(__file__)), "unity")

f = open(os.path.join(U, "patamar.bin"), "rb"); nv, ns = struct.unpack("<ii", f.read(8))
D = np.frombuffer(f.read(nv * 20), np.float32).reshape(nv, 5).astype(float)
SUB = []
for s in range(ns):
    n = struct.unpack("<i", f.read(4))[0]; SUB.append(np.frombuffer(f.read(n * 4), np.int32).reshape(-1, 3))
f = open(os.path.join(U, "rampa_corredor.bin"), "rb"); npc = struct.unpack("<i", f.read(4))[0]
RT = []
for _ in range(npc):
    n = struct.unpack("<i", f.read(4))[0]; RT.append(np.frombuffer(f.read(n * 36), np.float32).reshape(n, 3, 3).astype(float))
RT = np.concatenate(RT)
# corredor (XZ) e a cota da pista/calçada da rampa em qualquer ponto (o triângulo da rampa que contém o ponto)
tri_pol = [Polygon(t[:, [0, 2]]) for t in RT]
tri_ok = [(p, t) for p, t in zip(tri_pol, RT) if p.area > 1e-6]
COR = unary_union([p.buffer(0.02) for p, _ in tri_ok]).buffer(0.05).buffer(-0.05)
arv = STRtree([p for p, _ in tri_ok])
def z_rampa(x, z):
    q = Point(x, z); best = None
    for i in arv.query(q.buffer(0.6)):
        p, t = tri_ok[i]; d = p.distance(q)
        if best is None or d < best[0]: best = (d, t)
    if best is None: return None
    t = best[1]; a, b, c = t[:, [0, 2]]
    m = np.array([[b[0] - a[0], c[0] - a[0]], [b[1] - a[1], c[1] - a[1]]])
    try: l1, l2 = np.linalg.solve(m, [x - a[0], z - a[1]])
    except np.linalg.LinAlgError: return float(t[:, 1].mean())
    l1 = min(max(l1, 0), 1); l2 = min(max(l2, 0), 1 - l1)
    return float(t[0, 1] + l1 * (t[1, 1] - t[0, 1]) + l2 * (t[2, 1] - t[0, 1]))
P = D[:, :3]; UVv = D[:, 3:5]
TOPO = 6.25
# só o trecho do corredor DENTRO do bloco interessa (e onde a pista está abaixo do piso)
top_tris = SUB[0]
TOP = unary_union([Polygon(P[t][:, [0, 2]]).buffer(0) for t in top_tris if Polygon(P[t][:, [0, 2]]).area > 1e-6])
CORTE = COR.intersection(TOP.buffer(0.3))
print("área do corte no patamar: %.0f m²" % CORTE.area)

out_v = []; out_t = [[], []]
def add_tri(sub, pts3, uvs):
    i0 = len(out_v)
    for p, u in zip(pts3, uvs): out_v.append((p[0], p[1], p[2], u[0], u[1]))
    out_t[sub].append((i0, i0 + 1, i0 + 2))
def bary(tri2, q):
    a, b, c = tri2; m = np.array([[b[0] - a[0], c[0] - a[0]], [b[1] - a[1], c[1] - a[1]]])
    l1, l2 = np.linalg.solve(m, [q[0] - a[0], q[1] - a[1]]); return 1 - l1 - l2, l1, l2
def poligonos(g):
    if g.is_empty: return []
    if g.geom_type == "Polygon": return [g]
    return [x for x in getattr(g, "geoms", []) if x.geom_type == "Polygon"]
def triangular(poly):
    ext = np.array(poly.exterior.coords[:-1]); rings = [ext] + [np.array(r.coords[:-1]) for r in poly.interiors]
    pts = np.concatenate(rings); fins = np.cumsum([len(r) for r in rings]).astype(np.uint32)
    return pts, earcut.triangulate_float64(pts, fins).reshape(-1, 3)
# ---- piso (submalha 0): triângulo − corte, preservando a orientação e as UVs (baricêntrica)
cortados = 0
for t in SUB[0]:
    p3 = P[t]; tri2 = p3[:, [0, 2]]; pol = Polygon(tri2)
    if pol.area < 1e-8: continue
    if not pol.intersects(CORTE):
        add_tri(0, p3, UVv[t]); continue
    cortados += 1
    resto = pol.difference(CORTE)
    up = np.cross(p3[1] - p3[0], p3[2] - p3[0])[1] > 0
    for g in poligonos(resto):
        if g.area < 1e-6: continue
        pts, tt = triangular(g)
        for a, b, c in tt:
            q = [pts[a], pts[b], pts[c]]
            qs = []; us = []
            for qq in q:
                w = bary(tri2, qq); qs.append((qq[0], float(w[0] * p3[0, 1] + w[1] * p3[1, 1] + w[2] * p3[2, 1]), qq[1])); us.append(tuple(w[0] * UVv[t[0]] + w[1] * UVv[t[1]] + w[2] * UVv[t[2]]))
            n_up = np.cross(np.subtract(qs[1], qs[0]), np.subtract(qs[2], qs[0]))[1] > 0
            if n_up != up: qs = [qs[0], qs[2], qs[1]]; us = [us[0], us[2], us[1]]
            add_tri(0, qs, us)
# ---- muros externos (submalha 1): tira só o trecho dentro do corredor e ACIMA da pista
muros_cortados = 0
for t in SUB[1]:
    p3 = P[t]; n = np.cross(p3[1] - p3[0], p3[2] - p3[0]); L = np.linalg.norm(n)
    if L < 1e-9: continue
    n = n / L
    seg2 = p3[:, [0, 2]]
    if abs(n[1]) > 0.3 or not LineString(seg2).buffer(0.05).intersects(CORTE):
        add_tri(1, p3, UVv[t]); continue
    # coordenadas da parede: s ao longo da horizontal da face, y
    h = np.array([-n[2], 0.0, n[0]]); h /= np.linalg.norm(h); o = p3[0]
    S = [(float(np.dot(p - o, h)), float(p[1])) for p in p3]
    pol = Polygon(S)
    if pol.area < 1e-8: add_tri(1, p3, UVv[t]); continue
    s0, s1 = min(x[0] for x in S), max(x[0] for x in S)
    tirar = []
    ss = np.arange(s0, s1 + 0.25, 0.25)
    dentro = [CORTE.buffer(0.05).contains(Point(o[0] + h[0] * s, o[2] + h[2] * s)) for s in ss]
    i = 0
    while i < len(ss):
        if not dentro[i]: i += 1; continue
        j = i
        while j + 1 < len(ss) and dentro[j + 1]: j += 1
        a, b = ss[max(i - 1, 0)], ss[min(j + 1, len(ss) - 1)]
        perfil = []
        for s in np.linspace(a, b, max(2, int((b - a) / 0.25) + 1)):
            x, z = o[0] + h[0] * s, o[2] + h[2] * s
            zr = z_rampa(x, z); perfil.append((s, (zr if zr is not None else 99.0)))
        tirar.append(Polygon(perfil + [(b, 200.0), (a, 200.0)]).buffer(0))
        i = j + 1
    if not tirar: add_tri(1, p3, UVv[t]); continue
    muros_cortados += 1
    resto = pol.difference(unary_union(tirar))
    for g in poligonos(resto):
        if g.area < 1e-6: continue
        pts, tt = triangular(g)
        for a_, b_, c_ in tt:
            qs = []; us = []
            for k in (a_, b_, c_):
                s, y = pts[k]; w = bary(np.array(S), (s, y))
                qs.append(tuple(o + h * s + np.array([0, y - o[1], 0]))); us.append(tuple(w[0] * UVv[t[0]] + w[1] * UVv[t[1]] + w[2] * UVv[t[2]]))
            nn = np.cross(np.subtract(qs[1], qs[0]), np.subtract(qs[2], qs[0]))
            if np.dot(nn, n) < 0: qs = [qs[0], qs[2], qs[1]]; us = [us[0], us[2], us[1]]
            add_tri(1, qs, us)
# ---- muros de arrimo + mureta nas bordas do corte que ficam por dentro do bloco
def quad(sub, a, b, c, d, nrm, uvf):
    """quadrilátero a-b-c-d (ordem qualquer no plano); vira dois triângulos com a frente para nrm"""
    for tri in ((a, b, c), (a, c, d)):
        nn = np.cross(np.subtract(tri[1], tri[0]), np.subtract(tri[2], tri[0]))
        if np.dot(nn, nrm) < 0: tri = (tri[0], tri[2], tri[1])
        add_tri(sub, tri, [uvf(p) for p in tri])
borda = CORTE.boundary.intersection(TOP.buffer(-0.2))         # bordas internas (não a face externa do bloco)
segs = []
for g in ([borda] if borda.geom_type == "LineString" else list(getattr(borda, "geoms", []))):
    if g.geom_type != "LineString" or g.length < 0.3: continue
    c = list(g.coords)
    for i in range(len(c) - 1):
        a, b = np.array(c[i]), np.array(c[i + 1]); L = np.linalg.norm(b - a)
        if L < 1e-3: continue
        k = max(1, int(math.ceil(L / 1.0)))
        for j in range(k): segs.append((a + (b - a) * j / k, a + (b - a) * (j + 1) / k))
ESP, ALT = 0.20, 1.0
n_muro = 0; acum = 0.0
for a, b in segs:
    d = (b - a) / np.linalg.norm(b - a); nrm2 = np.array([-d[1], d[0]])
    mid = (a + b) / 2
    if CORTE.contains(Point(mid + nrm2 * 0.3)) == False: nrm2 = -nrm2          # nrm2 aponta para DENTRO do corredor
    za = z_rampa(*(a + nrm2 * 0.3)); zb = z_rampa(*(b + nrm2 * 0.3))
    if za is None or zb is None: continue
    za -= 0.30; zb -= 0.30                                                       # o pé do muro entra abaixo da calçada
    if min(za, zb) > TOPO - 0.05: continue
    L = float(np.linalg.norm(b - a))
    uvf = lambda p, a=a, d=d, s0=acum: (s0 / 5.0 + float(np.dot(np.array([p[0], p[2]]) - a, d)) / 5.0, p[1] / 5.0)
    n3 = np.array([nrm2[0], 0, nrm2[1]])
    A = (a[0], za, a[1]); B = (b[0], zb, b[1]); C = (b[0], TOPO, b[1]); Dd = (a[0], TOPO, a[1])
    quad(1, A, B, C, Dd, n3, uvf)                                                # face do arrimo (para o corredor)
    # mureta: face interna (continua o arrimo), topo, face externa
    a2 = a - nrm2 * ESP; b2 = b - nrm2 * ESP
    quad(1, (a[0], TOPO, a[1]), (b[0], TOPO, b[1]), (b[0], TOPO + ALT, b[1]), (a[0], TOPO + ALT, a[1]), n3, uvf)
    quad(1, (a[0], TOPO + ALT, a[1]), (b[0], TOPO + ALT, b[1]), (b2[0], TOPO + ALT, b2[1]), (a2[0], TOPO + ALT, a2[1]), np.array([0, 1, 0]), uvf)
    quad(1, (a2[0], TOPO, a2[1]), (b2[0], TOPO, b2[1]), (b2[0], TOPO + ALT, b2[1]), (a2[0], TOPO + ALT, a2[1]), -n3, uvf)
    acum += L; n_muro += 1
# tampas da mureta nas pontas (onde a mureta termina)
ends = {}
for a, b in segs:
    for p in (tuple(np.round(a, 3)), tuple(np.round(b, 3))): ends[p] = ends.get(p, 0) + 1
for p, k in ends.items():
    if k != 1: continue
    for a, b in segs:
        if tuple(np.round(a, 3)) == p or tuple(np.round(b, 3)) == p:
            d = (b - a) / np.linalg.norm(b - a); nrm2 = np.array([-d[1], d[0]])
            if not CORTE.contains(Point((a + b) / 2 + nrm2 * 0.3)): nrm2 = -nrm2
            q = np.array(p); q2 = q - nrm2 * ESP; fora = -d if tuple(np.round(a, 3)) == p else d
            quad(1, (q[0], TOPO, q[1]), (q2[0], TOPO, q2[1]), (q2[0], TOPO + ALT, q2[1]), (q[0], TOPO + ALT, q[1]), np.array([fora[0], 0, fora[1]]), lambda pp: (pp[0] / 5.0, pp[1] / 5.0))
            break
with open(os.path.join(U, "patamar_cortado.bin"), "wb") as f:
    f.write(struct.pack("<ii", len(out_v), 2)); f.write(np.array(out_v, np.float32).tobytes())
    for s in range(2): f.write(struct.pack("<i", len(out_t[s]) * 3)); f.write(np.array(out_t[s], np.int32).tobytes())
print(f"piso: {cortados} triângulos cortados | muros externos cortados {muros_cortados} | arrimo+mureta {n_muro} trechos ({acum:.0f} m) | saída v{len(out_v)} t{len(out_t[0]) + len(out_t[1])}")
# polígono do corte (para tirar o que estava no piso do patamar por cima dele: guarda-corpo, postes, bancos)
import json
with open(os.path.join(U, "corte_rampa.json"), "w") as f:
    json.dump([[list(map(float, c)) for c in g.exterior.coords] for g in poligonos(CORTE.buffer(0.15))], f)
