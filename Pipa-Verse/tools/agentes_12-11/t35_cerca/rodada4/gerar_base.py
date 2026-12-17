# t35 rodada 4 (13/11) — FORA do Unity: desenha a base que falta sob a balaustrada da laje da Laje Nova.
# Lê do disco as malhas R1_Bairro_LajeNova_Laje_Principal_Base e _Guarda_corpos (.asset, YAML) — transform do Bairro_LajeNova =
# translação (−10; 0,25; 323), conferida pela caixa que a prova mede no Play (−109,5…−50,2 / 369,9…395,3).
# Base nova = (pegada da base da cerca, 8 cm de folga) que está FORA do topo da laje, ligada ao muro (fecho convexo de cada pedaço com o
# trecho de laje vizinho) e RECORTADA exatamente no contorno da laje (não entra na laje: zero volume em comum, só encosta na parede dela).
# Saída: base4.txt (vértices xz do topo, triângulos do topo, arestas de fora a extrudar) para o t35_base4_*.cs e o relatório da simulação.
import sys, math, numpy as np, shapely
from shapely.geometry import Polygon, Point, MultiPolygon, box, LineString
from shapely.ops import unary_union
sys.path.insert(0, "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t20_sombra_chao/py"); sys.path.insert(0, "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/rodada4/py")
import malhas
A = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/R1_Bairro_LajeNova_"
OUT = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/rodada4/"
OFF = np.array([-10.0, 0.25, 323.0])
def malha(n):
    (nome, pos, tris), = malhas.ler(A + n + ".asset").values()
    return np.array(pos) + OFF, np.array([t for s in tris for t in s])
P, T = malha("Laje_Principal_Base"); G, TG = malha("Guarda_corpos")
TOPO = 15.25
# topo da laje = união dos triângulos de cima
tops = [Polygon(P[t][:, [0, 2]]) for t in T if abs(P[t][:, 1] - TOPO).max() < 0.01]
L = unary_union([t.buffer(0) for t in tops]).buffer(0)
print("topo da laje: área %.1f m², vértices %d, caixa %s" % (L.area, len(L.exterior.coords) - 1, np.round(L.bounds, 2)))
m = (G[:, 0] > -111) & (G[:, 0] < -48.5) & (G[:, 2] > 366.5) & (G[:, 2] < 397) & (G[:, 1] > 14.9)
F = G[m]
# pontos de base exatamente como a prova (menor y por célula de 0,25 m e mínimo local ±2 células)
cel = {}
for p in F:
    k = (math.floor(p[0] / .25), math.floor(p[2] / .25))
    if k not in cel or p[1] < cel[k][1]: cel[k] = p
base = [p for k, p in cel.items() if p[1] <= min(cel[(k[0]+a, k[1]+c)][1] for a in range(-2, 3) for c in range(-2, 3) if (k[0]+a, k[1]+c) in cel) + 0.01]
sem = [p for p in base if not L.covers(Point(p[0], p[2]))]
print("prova (ANTES): base %d pontos, sem apoio %d" % (len(base), len(sem)))
# pegada da base da cerca (vértices até 10 cm acima do pé), fora da laje
pe = F[F[:, 1] < F[:, 1].min() + 0.10]
fora = [Point(p[0], p[2]) for p in pe if not L.covers(Point(p[0], p[2]))]
peg = unary_union([q.buffer(0.08, quad_segs=2) for q in fora]).difference(L)
pedacos = list(peg.geoms) if isinstance(peg, MultiPolygon) else [peg]
# pedaços da cerca SEM PÉ (a mureta de baixo foi cortada pelo recorte de 12/11): ponto de base acima de 15,30 → o vão de 25 cm embaixo
# deles é fechado com uma MURETA de 15,25 até o fundo da peça (mesma altura do resto da base da balaustrada)
alto = [p for p in base if p[1] > 15.30]
MUR = None; topoMur = None
if alto:
    perto = np.zeros(len(F), bool)
    for p in alto: perto |= (np.abs(F[:, 0] - p[0]) < 0.6) & (np.abs(F[:, 2] - p[2]) < 0.6)
    yb = min(p[1] for p in alto); sel = F[perto & (F[:, 1] < yb + 0.05)]
    topoMur = float(yb)
    mp = unary_union([Point(x, z).buffer(0.06, quad_segs=2) for x, y, z in sel])
    mps = list(mp.geoms) if isinstance(mp, MultiPolygon) else [mp]
    junto = mp.buffer(0.35, quad_segs=2).buffer(-0.35, quad_segs=2)          # liga os balaústres do mesmo trecho (mureta contínua)
    grupos = list(junto.geoms) if isinstance(junto, MultiPolygon) else [junto]
    MUR = unary_union([g.convex_hull for g in grupos]).buffer(0)
    mps = list(MUR.geoms) if isinstance(MUR, MultiPolygon) else [MUR]
    print("mureta sob as peças sem pé: %d pedaço(s), área %.2f m², de %.2f até %.3f m" % (len(mps), MUR.area, TOPO, topoMur))
    pedacos += [g for g in (MUR.difference(L).geoms if isinstance(MUR.difference(L), MultiPolygon) else [MUR.difference(L)]) if g.area > 1e-5]
partes = []
for c in pedacos:
    if c.area < 1e-4: continue
    viz = c.buffer(1.6).intersection(L)            # laje logo ao lado
    partes.append(unary_union([c, viz]).convex_hull.difference(L))
B = unary_union(partes).buffer(0).simplify(0.01).difference(L).buffer(0)
partes = [g for g in (B.geoms if isinstance(B, MultiPolygon) else [B]) if g.area > 1e-3]
B = MultiPolygon(partes)
print("base nova: %d pedaço(s), área %.2f m², avanço máx para fora do muro %.2f m, volume em comum com a laje %.6f m²" % (
    len(partes), B.area, max(L.exterior.distance(Point(x, z)) for g in partes for x, z in g.exterior.coords), B.intersection(L).area))
# ===================== v2 (13/11, 09:xx) — o pé da base segue o CHÃO REAL de cada trecho =====================
# A simulação no Unity (base4_simular.txt 08:33) recusou a v1: o chão sob a base não é um só. Lido do disco (py/chao.py, os MESMOS
# colisores que o Unity acertou — reproduz 118 Patamar_Alto / 52 LN_R1_Q-2_5 / 2 Escada_Laje e a fresta de 651 mm):
#  - Patamar_Alto (LN_piso) plano em 12,25;
#  - LN_R1_Q-2_5 / Q-1_5 = CALÇADA da rua do R1 (12,40…12,45, inclinada), de z ≈ 367,4 até ≈ 369,8 na frente sul; meio-fio em z ≈ 367,0…367,4
#    e ASFALTO ao sul dele — a base não chega lá (conferido abaixo: área sobre asfalto/meio-fio = 0);
#  - Escada_Laje (degraus 12,25…15,1): a v1 punha base EM CIMA dos degraus e o fundo ligava degrau a piso (fresta de 651 mm).
# Conserto: (1) tira da base a pegada da escada (+3 mm): a base encosta na parede lateral da escada, não sobe nos degraus;
# (2) corta a base pelo contorno da calçada: pedaço "sobre a calçada" (fundo = calçada) e pedaço "sobre o piso" (fundo = 12,25); o degrau de
# 18 cm entre eles fica embaixo da calçada (não aparece); (3) na calçada inclinada, malha em grade de 25 cm e borda a cada 5 cm; fundo de
# CADA vértice na altura do chão medida ali (−5 mm), gravada no base4.txt com o ponto onde foi medida (o .cs mede de novo e confere).
import chao as CH
from shapely.geometry import LinearRing
M = CH.cena()
def polys(g):
    if g is None or g.is_empty: return []
    if g.geom_type in ("MultiPolygon", "GeometryCollection"): return [h for h in g.geoms if h.geom_type == "Polygon" and h.area > 1e-6]
    return [g] if g.geom_type == "Polygon" and g.area > 1e-6 else []
def pegada(m, subs=None, ymin=-1e9):
    ps = []
    for V, sb in zip(m.V, m.sub):
        if subs is not None and m.mats[sb] not in subs: continue
        if V[:, 1].max() < ymin: continue
        p = Polygon(V[:, [0, 2]])
        if p.area > 1e-7: ps.append(p.buffer(0))
    return unary_union(ps).buffer(0)
CX = box(-112, 364, -47, 398)
ESC = pegada([m for m in M if m.nome == "Escada_Laje"][0]).intersection(CX)
TIL = [m for m in M if m.nome.startswith("LN_R1_Q")]
CAL = unary_union([pegada(m, {"Rua_Calcada_LajeNova"}, 12.3) for m in TIL]).intersection(CX).buffer(0)
RUA = unary_union([pegada(m, {"Rua_Asfalto_LajeNova", "Meio_fio.002", "Faixa_amarela"}, 12.0) for m in TIL]).intersection(CX).buffer(0)
B1 = B
print("v2: base v1 %.2f m² — sobre a escada %.3f m², sobre a calçada %.2f m², sobre asfalto/meio-fio %.4f m²" % (
    B1.area, B1.intersection(ESC).area, B1.intersection(CAL).area, B1.intersection(RUA).area))
B2 = B1.difference(ESC.buffer(0.003, join_style=2)).difference(RUA.buffer(0.003, join_style=2)).buffer(0)
partes2 = []
for g in polys(B2):
    if g.area < 2e-3: continue
    for h in polys(g.intersection(CAL)): partes2.append(("C", h))
    for h in polys(g.difference(CAL)): partes2.append(("P", h))
partes2 = [(k, g) for k, g in partes2 if g.area > 2e-4]
B = unary_union([g for k, g in partes2]).buffer(0)
print("v2: base nova %.2f m² em %d pedaço(s): %d sobre a calçada (%.2f m²), %d sobre o piso 12,25 (%.2f m²)" % (B.area, len(partes2),
    sum(k == "C" for k, g in partes2), sum(g.area for k, g in partes2 if k == "C"), sum(k == "P" for k, g in partes2), sum(g.area for k, g in partes2 if k == "P")))
# ---- simulação da prova: apoio = laje ou base nova (sem a escada)
U = unary_union([L, B])
def apoiado(p):
    q = Point(p[0], p[2])
    if MUR is not None and MUR.covers(q) and -0.01 <= p[1] - topoMur <= 0.05: return True
    return U.buffer(1e-4).covers(q) and p[1] - TOPO <= 0.05
sem1 = [p for p in base if not apoiado(p)]
if MUR is not None:
    dentro_m = [p for p in F if MUR.buffer(-0.01).covers(Point(p[0], p[2])) and TOPO + 0.005 < p[1] < topoMur - 0.005]
    print("vértices da cerca DENTRO da mureta (interpenetração): %d" % len(dentro_m))
vb = F[F[:, 1] < 15.21]; semv = [p for p in vb if not U.buffer(1e-4).covers(Point(p[0], p[2]))]
print("prova (DEPOIS, simulada): base %d pontos, sem apoio %d %s | todos os vértices do pé da cerca: %d, sem apoio %d %s" % (
    len(base), len(sem1), [tuple(np.round(p, 2)) for p in sem1[:8]], len(vb), len(semv), [tuple(np.round(p, 2)) for p in semv[:8]]))
# ---- malha de cada pedaço
def densifica(ring, passo):
    out = []
    for j in range(len(ring)):
        p1 = np.array(ring[j]); p2 = np.array(ring[(j + 1) % len(ring)]); n = max(1, int(np.ceil(np.linalg.norm(p2 - p1) / passo)))
        out += [tuple(p1 + (p2 - p1) * k / n) for k in range(n)]
    return out
def anel_ccw(r, ccw):
    c = list(r.coords)[:-1]
    return c if LinearRing(c).is_ccw == ccw else c[::-1]
def floor_da_peca(tipo, x, z):
    """altura do chão onde o pedaço apoia: calçada (C) só nas submalhas da calçada; piso (P) = o primeiro chão"""
    if tipo == "C":
        ys = [y for m in TIL for y, mat in m.hits(x, z) if mat == "Rua_Calcada_LajeNova" and y > 12.3]
        return (max(ys), "calçada") if ys else None
    h = CH.chao(M, x, z); return (h[0], h[1] + "/" + h[2]) if h else None
linhas = []; nt = 0; na = 0; relat = []
pecas = [(k, g, TOPO) for k, g in partes2] + ([('M', g, topoMur) for g in polys(MUR)] if MUR is not None else [])
for i, (tipo, g, ytop) in enumerate(pecas):
    passo = 0.05 if tipo == "C" else 1e9
    ext = densifica(anel_ccw(g.exterior, True), passo); ints = [densifica(anel_ccw(r, False), passo) for r in g.interiors]
    gd = Polygon(ext, ints)
    if tipo == "C":     # grade de 25 cm: o fundo segue a calçada inclinada também no meio
        x0, z0, x1, z1 = gd.bounds; cel = []
        for gx in np.arange(np.floor(x0 / .25) * .25, x1, .25):
            for gz in np.arange(np.floor(z0 / .25) * .25, z1, .25): cel += polys(gd.intersection(box(gx, gz, gx + .25, gz + .25)))
    else: cel = [gd]
    vs = []; idx = {}
    def vid(x, z):
        k = (round(x, 4), round(z, 4))
        if k not in idx: idx[k] = len(vs); vs.append(k)
        return idx[k]
    tt = []
    for c in cel:
        for t in shapely.constrained_delaunay_triangles(c).geoms:
            if t.area < 1e-9 or not c.buffer(1e-6).covers(t): continue
            a, b, d = [vid(x, z) for x, z in list(t.exterior.coords)[:3]]
            if len({a, b, d}) < 3: continue
            ar = (vs[b][0]-vs[a][0])*(vs[d][1]-vs[a][1]) - (vs[d][0]-vs[a][0])*(vs[b][1]-vs[a][1])
            tt.append((a, d, b) if ar > 0 else (a, b, d))
    outros = unary_union([p[1] for j, p in enumerate(pecas) if j != i and p[0] != 'M'] or [Polygon()]) if tipo != 'M' else Polygon()
    arestas = []
    for ring in [ext] + ints:
        for j in range(len(ring)):
            p1, p2 = ring[j], ring[(j + 1) % len(ring)]
            meio = Point((p1[0] + p2[0]) / 2, (p1[1] + p2[1]) / 2)
            if tipo != 'M' and L.exterior.distance(meio) < 0.005: continue        # encosta na parede da laje
            if tipo != 'M' and not outros.is_empty and outros.distance(meio) < 0.001: continue   # junta calçada × piso: fica embaixo da calçada
            arestas.append((vid(*p1), vid(*p2)))
    # chão de cada vértice, medido 1 cm para dentro do pedaço (sem ambiguidade na borda da calçada/escada); M = apoia no topo (15,25)
    dentro = gd.buffer(-0.004)
    adj = {}
    for t in tt:
        for j in t: adj.setdefault(j, []).append(t)
    ch = []
    for vi, (x, z) in enumerate(vs):
        if tipo == 'M': ch.append((TOPO, x, z)); continue
        cand = []
        for r in (0.01, 0.006, 0.003):      # 1º: ponto a 1 cm (ou menos) do vértice, 4 mm para dentro do contorno
            for ang in np.linspace(0, 2 * np.pi, 16, endpoint=False):
                xs, zs = x + r * np.cos(ang), z + r * np.sin(ang)
                if dentro.contains(Point(xs, zs)): cand.append((xs, zs)); break
            if cand: break
        for t in sorted(adj.get(vi, []), key=lambda t: -Polygon([vs[j] for j in t]).area):   # 2º: rumo ao centro de um triângulo vizinho (sempre dentro)
            c = np.mean([vs[j] for j in t], 0); dv = c - np.array([x, z]); L_ = np.linalg.norm(dv)
            if L_ > 1e-9: cand.append(tuple(np.array([x, z]) + dv * min(0.01, 0.6 * L_) / L_))
        q = None
        for c in cand:
            f = floor_da_peca(tipo, *c); h = CH.chao(M, *c)
            if f is not None and h is not None and abs(h[0] - f[0]) <= 0.002: q = c; break
        if q is None: q = cand[0] if cand else (x, z)
        f = floor_da_peca(tipo, *q)
        h = CH.chao(M, *q)       # o que o raio do Unity acerta primeiro nesse ponto
        if f is None or h is None or abs(h[0] - f[0]) > 0.002: relat.append("DIVERGE peça %d v (%.3f; %.3f): esperado %s, raio %s" % (i, x, z, f, h))
        ch.append((f[0] if f else 12.25, q[0], q[1]))
    linhas.append(f"P {i} {'M' if tipo == 'M' else 'B'} {ytop:.4f} {len(vs)} {len(tt)} {len(arestas)} {tipo}")
    linhas += [f"v {x:.4f} {z:.4f} {c[0]:.4f} {c[1]:.4f} {c[2]:.4f}" for (x, z), c in zip(vs, ch)]
    linhas += [f"t {a} {b} {c}" for a, b, c in tt]
    linhas += [f"a {a} {b}" for a, b in arestas]
    nt += len(tt); na += len(arestas)
    pecas[i] = (tipo, g, ytop, vs, tt, arestas, ch)
    bb = g.bounds; print("   pedaço %d (%s): x %.2f..%.2f z %.2f..%.2f área %.2f m², %d vértices, %d tri de topo, %d faces de lado, chão %.3f..%.3f" % (
        i, {'C': 'calçada', 'P': 'piso 12,25', 'M': 'mureta'}[tipo], bb[0], bb[2], bb[1], bb[3], g.area, len(vs), len(tt), len(arestas), min(c[0] for c in ch), max(c[0] for c in ch)))
for r in relat[:20]: print(r)
print("vértices com chão divergente do raio: %d" % len(relat))
open(OUT + "base4.txt", "w", encoding="utf-8").write("# t35 rodada 4 v2: base sob a balaustrada (gerar_base.py). P idx tipo(B=base até o chão, M=mureta sobre 15,25) ytopo nv nt na apoio(C calçada/P piso/M) / v x z ychao xmedido zmedido (ychao = chão REAL medido em xmedido,zmedido, 1 cm para dentro do pedaço) / t i j k (topo, normal +y) / a i j (aresta de fora: CCW visto de cima)\n" + "\n".join(linhas) + "\n")
print("triângulos de topo %d, faces de lado %d (cada uma = 2 triângulos), fundo = topo" % (nt, na))
# ===================== simulação das conferências do t35_base4_sim.cs, fora do Unity =====================
EPS = 0.02
fresta = 0; afund = 0; onde = None; nam = 0
for tipo, g, ytop, vs, tt, ar, ch in pecas:
    if tipo == 'M': continue
    for a, b in ar:
        p1, p2 = np.array(vs[a]), np.array(vs[b]); L12 = np.linalg.norm(p2 - p1); n = max(1, int(np.ceil(L12 / 0.1))); e = min(EPS / max(L12, 1e-6), 0.25)
        for k in range(n + 1):
            t = e + (1 - 2 * e) * k / n; q = p1 + (p2 - p1) * t; fundo = (ch[a][0] + (ch[b][0] - ch[a][0]) * t) - 0.005
            h = CH.chao(M, *q); nam += 1
            if h is None: continue
            if fundo - h[0] > fresta: fresta = fundo - h[0]; onde = (np.round(q, 2), h[1], round(h[0], 3))
            afund = max(afund, h[0] - fundo)
print("SIMULAÇÃO .cs — fresta (pé da base acima do chão, %d amostras nas faces de fora): maior %.1f mm em %s; maior afundamento %.1f mm (5 mm de propósito)" % (nam, fresta * 1000, onde, afund * 1000))
pcs = [p for p in pecas if p[0] != 'M']
def fundos_xy(peca, X, Z):
    """fundo interpolado do pedaço nos pontos (X,Z) (vetorizado); NaN fora"""
    tipo, g, ytop, vs, tt, ar, ch = peca
    VS = np.array(vs); CHY = np.array([c[0] for c in ch]); T = np.array(tt); out = np.full(len(X), np.nan)
    A = VS[T[:, 0]]; Bv = VS[T[:, 1]]; C = VS[T[:, 2]]
    d = (Bv[:, 1] - C[:, 1]) * (A[:, 0] - C[:, 0]) + (C[:, 0] - Bv[:, 0]) * (A[:, 1] - C[:, 1]); d = np.where(np.abs(d) < 1e-12, 1e-12, d)
    for k in range(0, len(X), 2000):
        x = X[k:k + 2000, None]; z = Z[k:k + 2000, None]
        l1 = ((Bv[:, 1] - C[:, 1]) * (x - C[:, 0]) + (C[:, 0] - Bv[:, 0]) * (z - C[:, 1])) / d
        l2 = ((C[:, 1] - A[:, 1]) * (x - C[:, 0]) + (A[:, 0] - C[:, 0]) * (z - C[:, 1])) / d; l3 = 1 - l1 - l2
        ok = (l1 >= -1e-7) & (l2 >= -1e-7) & (l3 >= -1e-7); j = ok.argmax(1); tem = ok.any(1); r = np.arange(len(j))
        y = l1[r, j] * CHY[T[j, 0]] + l2[r, j] * CHY[T[j, 1]] + l3[r, j] * CHY[T[j, 2]] - 0.005
        out[k:k + 2000] = np.where(tem, y, np.nan)
    return out
# interpenetração (1): raio vertical a cada 4 cm dentro de cada pedaço — TODA superfície de chão/escada/rua que cruza o volume
#   (acima do fundo + 8 mm e abaixo do topo − 5 mm) conta; (2) faces VERTICAIS (meio-fio, parede da escada) amostradas a cada 2 cm
dentro_n = {}; exemplo = {}; nr = 0
for pc in pcs:
    x0, z0, x1, z1 = pc[1].bounds; X, Z = np.meshgrid(np.arange(x0 + 0.007, x1, 0.04), np.arange(z0 + 0.011, z1, 0.04)); X = X.ravel(); Z = Z.ravel()
    m_ = shapely.contains_xy(pc[1].buffer(-0.002), X, Z); X = X[m_]; Z = Z[m_]; FU = fundos_xy(pc, X, Z); nr += len(X)
    for x, z, fu in zip(X, Z, FU):
        if np.isnan(fu): continue
        for m in M:
            for y, mat in m.hits(x, z):
                if fu + 0.008 < y < pc[2] - 0.005: dentro_n[m.nome] = dentro_n.get(m.nome, 0) + 1; exemplo.setdefault(m.nome, (round(x, 3), round(y, 3), round(z, 3), round(fu, 3)))
nv_ = 0
for m in M:
    for V in m.V:
        if Polygon(V[:, [0, 2]]).area > 1e-4 or V[:, 1].max() < 12.0 or V[:, 1].min() > 15.25: continue
        ln_ = LineString(V[:, [0, 2]]) if np.ptp(V[:, [0, 2]], 0).max() > 1e-6 else Point(V[0, [0, 2]])
        if not B.buffer(0.01).intersects(ln_): continue
        n = max(2, int(np.ceil(max(np.linalg.norm(V[1] - V[0]), np.linalg.norm(V[2] - V[0]), np.linalg.norm(V[2] - V[1])) / 0.02)))
        for a_ in range(n + 1):
            for b_ in range(n + 1 - a_):
                w = (V[0] * (n - a_ - b_) + V[1] * a_ + V[2] * b_) / n; nv_ += 1
                for pc in pcs:
                    if not pc[1].buffer(-0.002).contains(Point(w[0], w[2])): continue
                    fu = fundos_xy(pc, np.array([w[0]]), np.array([w[2]]))[0]
                    if not np.isnan(fu) and fu + 0.008 < w[1] < pc[2] - 0.005: dentro_n[m.nome + "(vertical)"] = dentro_n.get(m.nome + "(vertical)", 0) + 1; exemplo.setdefault(m.nome + "(vertical)", (np.round(w, 3), round(fu, 3)))
print("SIMULAÇÃO — interpenetração: %d raios a cada 4 cm dentro da base + %d pontos de faces verticais perto dela; superfície de chão/escada/rua DENTRO do volume novo: %d %s %s" % (nr, nv_, sum(dentro_n.values()), dentro_n, exemplo))
mxe = 0; mne = 0; ne = 0
for pc in pcs:
    x0, z0, x1, z1 = pc[1].bounds; X, Z = np.meshgrid(np.arange(x0 + 0.013, x1, 0.05), np.arange(z0 + 0.017, z1, 0.05)); X = X.ravel(); Z = Z.ravel()
    m_ = shapely.contains_xy(pc[1].buffer(-0.005), X, Z); X = X[m_]; Z = Z[m_]; FU = fundos_xy(pc, X, Z)
    for x, z, f in zip(X, Z, FU):
        h = floor_da_peca(pc[0], x, z)
        if np.isnan(f) or h is None: continue
        ne += 1; mxe = max(mxe, f - h[0]); mne = min(mne, f - h[0])
print("SIMULAÇÃO — fundo × chão no meio dos pedaços (%d pontos a cada 5 cm): fundo acima do chão no máx %.1f mm, abaixo no máx %.1f mm" % (ne, mxe * 1000, -mne * 1000))
pis = {}
for pc in pcs:
    for c in pc[6]:
        h = CH.chao(M, c[1], c[2]); k = "%s@%s" % (h[2], h[1]) if h else "-"; pis[k] = pis.get(k, 0) + 1
print("SIMULAÇÃO — chão sob os vértices da base: %s; área sobre asfalto/meio-fio: %.4f m²; sobre a escada: %.4f m²" % (pis, B.intersection(RUA).area, B.intersection(ESC).area))
# vértices de malhas (render) dentro do volume novo — mesma regra do .cs (vértice até 1 cm acima do chão mais alto a ±2 mm = do próprio chão;
# cerca: até 6 cm abaixo do topo é o pé assentado 5 cm, como na laje inteira); malhas lidas do disco perto da base
def chao_max(x, z, r=0.002):
    ys = [h[0] for h in (CH.chao(M, x + a, z + b) for a, b in ((0, 0), (r, 0), (-r, 0), (0, r), (0, -r))) if h]
    return max(ys) if ys else None
import glob
RM = [("LN_R1_" + q + "_" + l, CH.Q + q + "_" + l + ".asset", np.zeros(3), None) for q in ("Q-2_5", "Q-1_5", "Q-2_6") for l in ("LOD0", "LOD1", "LOD2")]
RM += [("Patamar_Alto(render)", CH.R + "MalhaViaria/LN_R1/R1_Bairro_LajeNova_Patamar_Alto.asset", CH.OFF, None),
       ("Escada_Laje(render)", CH.R + "Recortes/Escada_Laje_t15.asset", CH.OFF + np.array([0, 0, 2.5299988]), None)]
for n_ in ("Laje_Caixa_e_Floreiras", "Guarda_corpos", "Guarda_corpos_T15_bordas", "Patamar_Medio", "Chao_Nivel_Baixo", "Praca_Piso"):
    RM.append((n_, CH.R + "MalhaViaria/LN_R1/R1_Bairro_LajeNova_" + n_ + ".asset", CH.OFF, None))
tot = {}; nver = 0
for nome_, arq_, off_, _ in RM:
    try: d_ = malhas.ler(arq_)
    except Exception as ex: print("   (não li %s: %s)" % (nome_, ex)); continue
    for fid_, (n2, pos_, tris_) in d_.items():
        V_ = np.array(pos_, dtype=np.float64) + off_
        m_ = shapely.contains_xy(B.buffer(1e-4), V_[:, 0], V_[:, 2]) | (shapely.contains_xy(MUR.buffer(1e-4), V_[:, 0], V_[:, 2]) if MUR is not None else False)
        for w in V_[m_]:
            nver += 1
            for pc in pecas:
                tipo, g, ytop = pc[0], pc[1], pc[2]
                if not g.buffer(1e-4).covers(Point(w[0], w[2])): continue
                eC = nome_ == "Guarda_corpos"
                yb = TOPO + 0.005 if tipo == 'M' else 11.0; yt = ytop - (0.06 if eC else 0.005)
                if not (yb < w[1] < yt): continue
                if tipo != 'M' and not eC:
                    ym = chao_max(w[0], w[2])
                    if ym is None or w[1] < ym + 0.01: break
                tot[nome_] = tot.get(nome_, 0) + 1; break
print("SIMULAÇÃO — vértices de malhas (Q-2_5/Q-1_5/Q-2_6 LOD0-2, Patamar, Escada, Caixa_e_Floreiras, cerca, T15_bordas, Patamar_Medio, Chao_Nivel_Baixo, Praca_Piso) sobre a base: %d; DENTRO do volume: %d %s" % (nver, sum(tot.values()), tot))
