# 30/10/2026 — conjuntos 2 e 3 do AliExpress (roupas de dança infantis de paetê), agente A2/A3.
#   Conjunto 2: vestidinho regata de paetê, gola alta (zíper invisível atrás), cavas nadador, 2 fendas na barra da frente,
#               debrum de cetim em gola/cavas/barra/fendas + short de paetê de cós elástico (cetim).
#   Conjunto 3: cropped frente-única de paetê (gola alta americana, cavas profundas) + saia curta de babados em camadas.
# Método: a peça é um MOLDE PLANO em (ângulo em volta do corpo, altura) — contorno exato (gola, cavas, fendas, barra) por
# triangulação de Delaunay com as bordas como restrição — vestido no corpo por um campo de raio medido na pele
# (raio horizontal a partir do eixo do tronco/pescoço): pele + folga, tecido esticado sobre as concavidades (envoltória
# convexa em cada anel e côncava em cada vertical: o pano cai do busto ao quadril), godê abaixo do quadril.
# Paetê: material procedural próprio (escamas refletivas de 3 mm com inclinação aleatória + ondas de paetê virado).
import bpy, bmesh, numpy as np, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import delaunay_2d_cdt, intersect_point_line, convex_hull_2d
import camisa
from camisa import corpo_bvh, lacos_borda, C_PESCOCO

GRAU = np.pi / 180


# ------------------------------------------------------------------ corpo sem braços (raios do tronco não batem no braço)
def corpo_tronco():
    dg = bpy.context.evaluated_depsgraph_get(); V = []; F = []
    for n in ('Corpo_F_6_pele', 'Corpo_F_3_pele'):
        o = bpy.data.objects[n]; oe = o.evaluated_get(dg); me = oe.to_mesh(); b = len(V)
        nomes = {g.index: g.name for g in o.vertex_groups}
        braco = np.zeros(len(o.data.vertices), bool)
        for v in o.data.vertices:
            if v.groups:
                g = max(v.groups, key=lambda g: g.weight)
                nm = nomes.get(g.group, '')
                braco[v.index] = ('Arm' in nm or 'Hand' in nm) and g.weight > 0.3
        V += [o.matrix_world @ v.co for v in me.vertices]
        F += [tuple(i + b for i in p.vertices) for p in me.polygons if not all(braco[i] for i in p.vertices)]
        oe.to_mesh_clear()
    return BVHTree.FromPolygons(V, F)


def cy(z):
    """Centro (y) do eixo: tronco 0,025 → pescoço 0,056."""
    t = min(1.0, max(0.0, (z - 1.04) / 0.09)); t = t * t * (3 - 2 * t)
    return 0.025 + (C_PESCOCO.y - 0.025) * t


def z_gola(P, th):
    """Altura da costura da gola (base do pescoço) no ângulo th (graus; 270 = frente, 90 = costas)."""
    return camisa.z_base(P, th * GRAU)


# ------------------------------------------------------------------ campo de raio r(θ, z)
class Campo:
    def __init__(self, P):
        self.P = P
        self.th = np.arange(0.0, 360.0, 0.5)                     # graus
        self.z = np.arange(P['z_min'] - 0.012, P['z_max'] + 0.012, 0.004)
        chave = ('a23_pele', round(float(self.z[0]), 4), len(self.z), tuple(P.get('por_cima', [])))
        cache = bpy.app.driver_namespace.get(chave)
        if cache is not None and not np.isnan(cache).any(): R = cache.copy()
        else:
            R = self._medir()
            bpy.app.driver_namespace[chave] = R.copy()
        self.pele = R.copy()
        self.r = self._vestir(R)

    def _medir(self):
        corpo = corpo_tronco()
        extras = [camisa.bvh_de(n) for n in self.P.get('por_cima', []) if bpy.data.objects.get(n)]
        nt, nz = len(self.th), len(self.z)
        R = np.full((nz, nt), np.nan)
        ct, st = np.cos(self.th * GRAU), np.sin(self.th * GRAU)
        for i, z in enumerate(self.z):
            c = Vector((0.0, cy(z), z))
            for k in range(nt):
                d = Vector((ct[k], st[k], 0.0))
                h = corpo.ray_cast(c + d * 0.35, -d, 0.36)
                r = (h[0] - c).dot(d) if h[0] is not None and h[1].dot(d) > 0 else np.nan
                for B in extras:                                  # peças de baixo (short): o pano passa por cima
                    h2 = B.ray_cast(c + d * 0.35, -d, 0.36)
                    if h2[0] is not None: r = max((h2[0] - c).dot(d), r) if not np.isnan(r) else (h2[0] - c).dot(d)
                R[i, k] = r
        for i in range(nz):                                       # buracos (axila) por interpolação circular
            ok = ~np.isnan(R[i])
            if ok.sum() < 8: R[i] = np.nan; continue                 # fileira quase sem pele: copia da vizinha
            idx = np.arange(nt); io = idx[ok]
            R[i] = np.interp(idx, np.r_[io - nt, io, io + nt], np.r_[R[i][ok], R[i][ok], R[i][ok]])
        for i in range(nz):
            if np.isnan(R[i]).all():
                j = min((j for j in range(nz) if not np.isnan(R[j]).all()), key=lambda j: abs(j - i)); R[i] = R[j]
        return (R + R[:, self._esp()]) / 2                         # simétrico

    def _esp(self):
        """Índice do ângulo espelhado (x → −x): θ → 180 − θ."""
        return (np.round(((180.0 - self.th) % 360.0) / 0.5).astype(int)) % len(self.th)

    def _vestir(self, R):
        P = self.P; th, zz = self.th, self.z; nt = len(th)
        out = R.copy()
        # folga: menor junto à gola, P['folga'] no corpo
        zg = np.array([z_gola(P, t) for t in th])
        for i, z in enumerate(zz):
            w = np.clip((zg - z) / 0.05, 0, 1); w = w * w * (3 - 2 * w)
            out[i] = R[i] + P['folga_gola'] + (P['folga'] - P['folga_gola']) * w
        # envoltória convexa em cada anel abaixo da cava (o pano não entra nas concavidades)
        for i, z in enumerate(zz):
            if z > P['z_hull']: continue
            x = out[i] * np.cos(th * GRAU); y = out[i] * np.sin(th * GRAU)
            pts = [(float(a), float(b)) for a, b in zip(x, y)]
            hi = sorted(convex_hull_2d(pts)); hp = np.array([pts[j] for j in hi])
            ang = np.arctan2(hp[:, 1], hp[:, 0]) % (2 * np.pi); o = np.argsort(ang); hp = hp[o]; ang = ang[o]
            for k in range(nt):
                a = th[k] * GRAU; d = np.array([np.cos(a), np.sin(a)])
                j = np.searchsorted(ang, a) % len(ang); A_, B_ = hp[j - 1], hp[j]
                # raio que sai do centro na direção d cruza o segmento A-B
                M = np.array([d, A_ - B_]).T
                try: s, _ = np.linalg.solve(M, A_)
                except np.linalg.LinAlgError: continue
                if s > out[i, k]: out[i, k] = s
        # envoltória côncava em cada vertical (o pano cai reto do busto/omoplata ao quadril). Nos lados (cava) ela só começa
        # abaixo da cava — o ombro, que fica de fora, não pode empurrar a lateral do vestido para fora
        def envoltoria(zs, rs):
            if len(zs) < 2: return rs
            casca = []                                         # casco superior (monotone chain)
            for p in zip(zs, rs):
                while len(casca) >= 2:
                    (x1, y1), (x2, y2) = casca[-2], casca[-1]
                    if (x2 - x1) * (p[1] - y1) - (y2 - y1) * (p[0] - x1) >= 0: casca.pop()
                    else: break
                casca.append(p)
            return np.maximum(rs, np.interp(zs, [c[0] for c in casca], [c[1] for c in casca]))
        sel = np.where(zz <= P['z_env'])[0]; sel_l = np.where(zz <= P['z_cava'] - 0.015)[0]
        for k in range(nt):
            w = min(1.0, max(0.0, (abs(math.cos(th[k] * GRAU)) - 0.35) / 0.40)); w = w * w * (3 - 2 * w)
            a_ = out[:, k].copy(); a_[sel] = envoltoria(zz[sel], out[sel, k])
            b_ = out[:, k].copy(); b_[sel_l] = envoltoria(zz[sel_l], out[sel_l, k])
            out[:, k] = a_ * (1 - w) + b_ * w
        # abaixo da parte mais larga do quadril o pano cai reto (nunca volta para dentro)
        for k in range(nt):
            for i in range(len(zz) - 2, -1, -1):
                if zz[i] < P['z_quadril'] + 0.05: out[i, k] = max(out[i, k], out[i + 1, k])
        # godê abaixo do quadril
        for i, z in enumerate(zz):
            if z < P['z_quadril']:
                t = (P['z_quadril'] - z) / (P['z_quadril'] - P['z_min']); out[i] += P['gode'] * t ** P.get('gode_exp', 1.4)
        # alisa (gaussiano circular em θ, linear em z) e nunca a menos de min_pele da pele
        for _ in range(P.get('alisar_campo', 6)):
            out = (np.roll(out, 1, 1) + 2 * out + np.roll(out, -1, 1)) / 4
            out[1:-1] = (out[:-2] + 2 * out[1:-1] + out[2:]) / 4
        out = np.maximum(out, R + P['min_pele'])
        # gola alta: cilindro (levemente cônico) sobre o pescoço na altura da costura — calculado à parte em ponto()
        rn = np.array([np.interp(zg[k] + 0.014, zz, R[:, k]) for k in range(nt)])     # pescoço no meio da gola
        for _ in range(40): rn = (np.roll(rn, 1) + 2 * rn + np.roll(rn, -1)) / 4
        self.rn = rn
        return out

    def r_em(self, th, z):
        """Raio por interpolação bilinear (th em graus, qualquer volta)."""
        t = (th % 360.0) / 0.5; k = int(t) % len(self.th); g = t - int(t); k2 = (k + 1) % len(self.th)
        fz = (z - self.z[0]) / 0.004; i = min(len(self.z) - 2, max(0, int(fz))); f = min(1.0, max(0.0, fz - i))
        r0 = self.r[i, k] * (1 - g) + self.r[i, k2] * g; r1 = self.r[i + 1, k] * (1 - g) + self.r[i + 1, k2] * g
        return r0 * (1 - f) + r1 * f

    def r_gola(self, th, z):
        P = self.P; t = (th % 360.0) / 0.5; k = int(t) % len(self.th); g = t - int(t)
        rn = self.rn[k] * (1 - g) + self.rn[(k + 1) % len(self.th)] * g
        r = rn + P['folga_gola'] + P.get('cone_gola', 0.25) * (z_gola(P, th) + 0.014 - z)
        fz = (z - self.z[0]) / 0.004; i = min(len(self.z) - 2, max(0, int(fz))); f = min(1.0, max(0.0, fz - i))
        pele = self.pele[i, k] * (1 - f) + self.pele[i + 1, k] * f
        return max(r, pele + 0.003)

    def ponto(self, th, z):
        r = self.r_gola(th, z) if z >= z_gola(self.P, th) - 1e-5 else self.r_em(th, z)
        a = th * GRAU
        return Vector((r * math.cos(a), cy(z) + r * math.sin(a), z))

    def raio_medio(self, z):
        """Raio de referência da fileira (frente e costas, ±30°) para a métrica do molde."""
        ks = [k for k, t in enumerate(self.th) if abs(t - 270) <= 30 or abs(t - 90) <= 30]
        fz = (z - self.z[0]) / 0.004; i = min(len(self.z) - 1, max(0, int(round(fz))))
        return float(np.mean(self.r[i, ks]))


# ------------------------------------------------------------------ molde plano (θ, z) → malha
def polilinha(f, a, b, passo_m, campo):
    """Pontos de uma curva paramétrica f(t)->(θ, z), t∈[a,b], a cada ~passo_m metros no corpo (sem o último ponto)."""
    ts = np.linspace(a, b, 400); P3 = [campo.ponto(*f(t)) for t in ts]
    L = np.r_[0, np.cumsum([(P3[i + 1] - P3[i]).length for i in range(len(P3) - 1)])]
    n = max(2, int(round(L[-1] / passo_m)))
    return [f(float(np.interp(L[-1] * j / n, L, ts))) for j in range(n)]


def dentro(pt, poly):
    x, y = pt; c = False; n = len(poly)
    for i in range(n):
        x1, y1 = poly[i]; x2, y2 = poly[(i + 1) % n]
        if (y1 > y) != (y2 > y) and x < x1 + (y - y1) * (x2 - x1) / (y2 - y1): c = not c
    return c


def malha_do_molde(campo, contorno, furos, passo=0.007, passo_borda=0.004, th0=90.0):
    """contorno/furos em (θ graus, z). Métrica do molde: u = (θ − th0)·raio_médio(z). Devolve bmesh no mundo."""
    zs = np.arange(min(p[1] for p in contorno) - 0.01, max(p[1] for p in contorno) + 0.01, 0.002)
    rm = np.array([campo.raio_medio(z) for z in zs])
    for _ in range(10): rm[1:-1] = (rm[:-2] + 2 * rm[1:-1] + rm[2:]) / 4
    RM = lambda z: float(np.interp(z, zs, rm))
    uv = lambda p: ((p[0] - th0) * GRAU * RM(p[1]), p[1])
    th_de = lambda u, z: th0 + u / RM(z) / GRAU
    co2 = []; ed = []; polys = []
    def arredondar(pl, voltas=4):                # cantos da cava (encontro com a gola) arredondados: a dobra não vira espinho
        P = [uv(p) for p in pl]; n = len(P)
        for _ in range(voltas):
            P = [((P[i - 1][0] + 2 * P[i][0] + P[(i + 1) % n][0]) / 4, (P[i - 1][1] + 2 * P[i][1] + P[(i + 1) % n][1]) / 4) for i in range(n)]
        return [(th_de(u, z), z) for u, z in P]
    furos = [arredondar(f) for f in furos]
    for poly in [contorno] + furos:
        b = len(co2); n = len(poly)
        co2 += [uv(p) for p in poly]; ed += [(b + i, b + (i + 1) % n) for i in range(n)]
        polys.append([uv(p) for p in poly])
    bord = np.array(co2)
    # pontos internos em grade intercalada
    zmin, zmax = bord[:, 1].min(), bord[:, 1].max(); umin, umax = bord[:, 0].min(), bord[:, 0].max()
    from mathutils.kdtree import KDTree
    kd = KDTree(len(co2)); [kd.insert((u, z, 0), i) for i, (u, z) in enumerate(co2)]; kd.balance()
    row = 0
    for z in np.arange(zmin + passo * 0.5, zmax, passo * 0.866):
        off = passo * 0.5 * (row % 2); row += 1
        for u in np.arange(umin + off, umax, passo):
            if not dentro((u, z), polys[0]) or any(dentro((u, z), f) for f in polys[1:]): continue
            if kd.find((u, z, 0))[2] < passo * 0.55: continue
            co2.append((u, z))
    vco, eo, fo, ov, oe, of = delaunay_2d_cdt([Vector(c) for c in co2], ed, [list(range(len(contorno)))], 1, 1e-7)
    bm = bmesh.new()
    vs = [bm.verts.new(campo.ponto(th_de(c[0], c[1]), c[1])) for c in vco]
    for f in fo:
        cen = (sum(vco[i][0] for i in f) / 3, sum(vco[i][1] for i in f) / 3)
        if any(dentro(cen, fp) for fp in polys[1:]): continue
        try: bm.faces.new([vs[i] for i in f])
        except ValueError: pass
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)           # costura do meio das costas
    bm.normal_update()
    fora = sum(1 for f in bm.faces if f.normal.dot(Vector((f.calc_center_median().x, f.calc_center_median().y - 0.03, 0))) > 0)
    if fora < len(bm.faces) / 2: bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    bm.normal_update()
    return bm


def alisar(bm, voltas=8, min_pele=0.004, peso=0.5, filtro=None):
    """Laplaciano no miolo (bordas paradas), nunca a menos de min_pele do corpo."""
    corpo = corpo_bvh()
    vs = [v for v in bm.verts if not v.is_boundary and (filtro is None or filtro(v))]
    for _ in range(voltas):
        novos = {v: v.co.lerp(sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges), peso) for v in vs}
        for v, c in novos.items():
            h = corpo.find_nearest(c)
            if h[0] is not None and (c - h[0]).dot(h[1]) < min_pele: c = h[0] + h[1] * min_pele
            v.co = c


def afastar_de(bm, nomes_objs, folga=0.004, zmax=9.0):
    """Peça de cima sempre 'folga' por fora das peças de baixo (BVH das malhas) — nada entra em nada."""
    n = 0
    for nome in nomes_objs:
        if not bpy.data.objects.get(nome): continue
        B = camisa.bvh_de(nome)
        for v in bm.verts:
            if v.co.z > zmax: continue
            h = B.find_nearest(v.co, 0.03)
            if h[0] is None: continue
            fora = Vector((h[0].x, h[0].y - 0.03, 0)).normalized()
            nn = h[1] if h[1].dot(fora) > 0 else -h[1]
            d = (v.co - h[0]).dot(nn)
            if d < folga: v.co = h[0] + nn * folga; n += 1
    return n


def atributo_debrum(bm, z_ignorar=None):
    """'debrum' = distância em linha reta (m) à borda aberta mais perto (pinta o debrum de cetim com beirada lisa)."""
    pol = [[v.co.copy() for v in l] for l in lacos_borda(bm)]
    segs = [(a, b) for pts in pol for a, b in zip(pts, pts[1:] + pts[:1])]
    from mathutils.kdtree import KDTree
    kd = KDTree(len(segs)); [kd.insert((a + b) / 2, i) for i, (a, b) in enumerate(segs)]; kd.balance()
    ld = bm.verts.layers.float.get('debrum') or bm.verts.layers.float.new('debrum')
    for v in bm.verts:
        best = 1.0
        for (_, i, d) in kd.find_n(v.co, 14):
            if d > 0.04: continue
            a, b = segs[i]; q, t = intersect_point_line(v.co, a, b); t = min(1.0, max(0.0, t)); best = min(best, (a.lerp(b, t) - v.co).length)
        v[ld] = best
    return ld


def refinar_borda(bm, dist=0.012, max_len=0.004, vezes=1):
    """Malha mais fina perto das bordas (a beirada pintada do debrum sai lisa)."""
    for _ in range(vezes):
        bv = [v.co.copy() for v in bm.verts if v.is_boundary]
        from mathutils.kdtree import KDTree
        kd = KDTree(len(bv)); [kd.insert(c, i) for i, c in enumerate(bv)]; kd.balance()
        ed = [e for e in bm.edges if e.calc_length() > max_len and all(kd.find(v.co)[2] < dist for v in e.verts)]
        bmesh.ops.subdivide_edges(bm, edges=ed, cuts=1, use_grid_fill=True)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])


# ------------------------------------------------------------------ VESTIDO (conjunto 2)
VESTIDO = dict(z_min=0.545, z_max=1.215, z_hull=1.00, z_env=1.10, z_quadril=0.735, gode=0.040, gode_exp=1.35,
               folga=0.008, folga_gola=0.0055, min_pele=0.005, cone_gola=0.25,
               z_gola_frente=1.156, z_gola_lados=1.184, z_gola_costas=1.178, alt_gola=0.027, alt_gola_frente=0.033,
               z_cava=1.000, th_cava_frente=318.0, th_cava_costas=402.0, exp_cava=0.55, exp_costas=0.35,
               fenda_x=0.056, fenda_alt=0.080, fenda_meia=0.0055, por_cima=['A2_Short_roxo'])


def contorno_vestido(campo, P, pb=0.004):
    zt = lambda th: z_gola(P, th) + P['alt_gola'] + (P.get('alt_gola_frente', P['alt_gola']) - P['alt_gola']) * max(0.0, -math.sin(th * GRAU)) ** 2
    hem = P['z_min']
    # ângulos das fendas (x = ±fenda_x na barra, na frente)
    def th_x(x):
        ts = np.arange(270.0, 360.0, 0.1); xs = [campo.ponto(t, hem).x for t in ts]
        return float(np.interp(x, xs, ts))
    tf = th_x(P['fenda_x']); tfe = 540.0 - tf                    # direita (+x) e espelho (esquerda)
    pts = []
    def barra(a, b):                                              # barra reta de θ=a até θ=b
        return polilinha(lambda t: (t, hem), a, b, pb, campo)
    def fenda(tc):
        r = campo.r_em(tc, hem); dth = P['fenda_meia'] / r / GRAU
        topo = (tc, hem + P['fenda_alt'])
        sobe = polilinha(lambda t: (tc - dth * (1 - t), hem + P['fenda_alt'] * t), 0, 1, pb, campo)
        desce = polilinha(lambda t: (tc + dth * t, hem + P['fenda_alt'] * (1 - t)), 0, 1, pb, campo)
        return sobe + desce, tc - dth, tc + dth
    fe, a1, b1 = fenda(tfe); fd, a2, b2 = fenda(tf)
    pts += barra(90.0, a1) + fe + barra(b1, a2) + fd + barra(b2, 450.0)
    pts += polilinha(lambda t: (450.0, hem + (zt(450.0) - hem) * t), 0, 1, pb, campo)        # costura das costas (some)
    pts += polilinha(lambda t: (450.0 - 360.0 * t, zt(450.0 - 360.0 * t)), 0, 1, pb, campo)  # topo da gola
    pts += polilinha(lambda t: (90.0, zt(90.0) + (hem - zt(90.0)) * t), 0, 1, pb, campo)
    return pts, cavas(campo, P, pb)


def cavas(campo, P, pb=0.004):
    """Cavas nadador: da costura da gola (frente e costas) descendo em curva até a lateral em z_cava (fundo redondo)."""
    furos = []
    tF, tB = P['th_cava_frente'], P['th_cava_costas']; zc = P['z_cava']; e = P['exp_cava']
    zF, zB = z_gola(P, tF), z_gola(P, tB)
    # borda da frente: s de 1 (gola) a 0 (fundo); θ = 360 − (360 − tF)·s^e
    frente = polilinha(lambda t: (360.0 - (360.0 - tF) * (1 - t) ** e, zF + (zc - zF) * t), 0, 1, pb, campo)
    costas = polilinha(lambda t: (360.0 + (tB - 360.0) * t ** P.get('exp_costas', e), zc + (zB - zc) * t), 0, 1, pb, campo)
    gola = polilinha(lambda t: (tB + (tF - tB) * t, z_gola(P, tB + (tF - tB) * t)), 0, 1, pb, campo)
    d = frente + costas + gola
    furos.append(d)
    furos.append([((180.0 - th) % 360.0 if (180.0 - th) % 360.0 >= 90 else (180.0 - th) % 360.0 + 360.0, z) for th, z in d][::-1])
    return furos


def montar_vestido(P=VESTIDO, debug=False):
    campo = Campo(P)
    cont, furos = contorno_vestido(campo, P)
    bm = malha_do_molde(campo, cont, furos, passo=0.0075)
    print('  molde:', len(bm.verts), 'vért', len(bm.faces), 'faces;', 'bordas', [len(l) for l in lacos_borda(bm)])
    alisar(bm, voltas=4, min_pele=P['min_pele'])
    for _ in range(3):                                            # por fora do short (≥ 5 mm) e liso
        n = afastar_de(bm, P.get('por_cima', []), 0.005, zmax=0.86)
        alisar(bm, voltas=2, min_pele=P['min_pele'])
    print('  empurrados para fora do short:', n, afastar_de(bm, P.get('por_cima', []), 0.0045, zmax=0.86))
    acabar(bm)
    puxador_ziper(bm, campo, P)
    return bm, campo


# ------------------------------------------------------------------ SHORT de paetê (conjunto 2): shorts.py sem o arco do
# dolphin (barra reta), perna solta abrindo para a barra, cós de elástico largo de cetim, debrum de cetim na barra
SHORT = dict(z_cos=0.830, folga=0.004, z_coxa=0.50, z_barra=0.082, r_coxa=0.060, r_barra=0.056, vao_entre_pernas=0.004,
             z_entre=0.618, arco=0.0, arco_ang=58.0, folga_coxa=0.014, cos=0.034, debrum=0.006,
             solta_topo=0.008, solta_barra=0.022, z_solta=0.72)


def soltar_pernas(bm, P):
    """Perna do short solta: abaixo de z_solta o tecido abre (pelo eixo da perna) uma folga extra que cresce até a barra.
    Deslocamento liso (sem medir a pele de novo: o molde já está fora dela) — medir por raio fazia dobras na virilha."""
    from calca import PERNA
    for v in bm.verts:
        z = v.co.z
        if z > P['z_solta'] or z < P['z_entre'] - 0.03: continue
        lado = 1 if v.co.x > 0 else -1; c = Vector((*PERNA[lado], z))
        d = Vector((v.co.x - c.x, v.co.y - c.y, 0)); r = d.length
        if r < 1e-6: continue
        d /= r
        t = min(1.0, max(0.0, (P['z_solta'] - z) / (P['z_solta'] - P['z_entre'])))
        extra = P['solta_topo'] * t + (P['solta_barra'] - P['solta_topo']) * t ** 2
        fator = min(1.0, max(0.0, (d.x * lado + 0.7) / 0.7))      # lado de dentro (entre as pernas) não abre
        q = min(1.0, max(0.0, (abs(v.co.x) - 0.025) / 0.05)); fator *= q * q * (3 - 2 * q)   # nem perto do meio (virilha)
        v.co = c + d * (r + extra * fator)


def montar_short(P=SHORT):
    import calca, jeans, bermuda, shorts
    bm = calca.base(P)
    jeans.apertar(bm, folga_coxa=P['folga_coxa'], folga_joelho=0.02, folga_barra=0.06, z_ini=0.72)
    soltar_pernas(bm, P)
    bermuda.separar_pernas(bm)
    jeans.achatar_virilha(bm)
    shorts.cortar_pernas(bm, P)
    jeans.achatar_virilha(bm)
    shorts.alisar_faixa(bm, P['z_entre'] - 0.01, P['z_entre'] + 0.05)
    # virilha e fundo lisos (frente e costas do meio, sem mossa): Laplaciano forte com peso suave
    def peso(v):
        wx = max(0.0, 1 - abs(v.co.x) / 0.06); wz = max(0.0, 1 - abs(v.co.z - 0.665) / 0.07)
        return (wx * wx * (3 - 2 * wx)) * (wz * wz * (3 - 2 * wz))
    alisar(bm, voltas=40, min_pele=0.005, peso=0.5, filtro=lambda v: peso(v) > 0.05)
    print('  volume da virilha', round(jeans.volume_virilha(bm) * 1000, 1), 'mm')
    lay = bm.faces.layers.int.new('peca')
    shorts.cos_elastico(bm, P, lay)
    shorts.debrum_pernas(bm, P, lay)
    return bm


# ------------------------------------------------------------------ acabamento: debrum, bainha (espessura), zíper
def bainha(bm, laco, comp=0.009, esp=0.0022, tag=10):
    """Como camisa.bainha, mas o lado do pano vem do centro das faces ligadas ao vértice (na triangulação do molde há
    vértices de borda sem vizinho de dentro: o camisa.bainha usava +z e a dobra saía para FORA, em lasca sobre o pano)."""
    bm.normal_update(); n = len(laco); novos = []
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    D = []
    for i, v in enumerate(laco):
        tg = (laco[(i + 1) % n].co - laco[i - 1].co)
        if tg.length < 1e-7: tg = laco[(i + 2) % n].co - laco[i - 2].co
        tg.normalize(); nn = v.normal
        d = nn.cross(tg).normalized()
        ref = sum((f.calc_center_median() for f in v.link_faces), Vector()) / max(1, len(v.link_faces)) - v.co
        if d.dot(ref) < 0: d = -d
        D.append((d, nn))
    for _ in range(2):                                           # direções lisas ao longo da borda
        D = [(((D[i - 1][0] + D[i][0] * 2 + D[(i + 1) % n][0]) / 4).normalized(), D[i][1]) for i in range(n)]
    antes = set(bm.faces)
    for v, (d, nn) in zip(laco, D): novos.append(bm.verts.new(v.co + d * comp - nn * esp))
    for i in range(n):
        j = (i + 1) % n
        try: f = bm.faces.new((laco[j], laco[i], novos[i], novos[j])); f[lay] = tag
        except ValueError: pass
        e = bm.edges.get((laco[i], laco[j]))
        if e: e.smooth = False
    return novos


def acabar(bm, comp=0.009, esp=0.0022):
    """Debrum pintado ('debrum' = distância à borda) + bainha de cada borda dobrada para dentro (tag 10 = forro/debrum)."""
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    for f in bm.faces: f[lay] = 0
    atributo_debrum(bm)
    for l in lacos_borda(bm):
        bainha(bm, l, comp=comp, esp=esp)
    return lay


def puxador_ziper(bm, campo, P, th=90.0):
    """Puxador do zíper invisível no alto da gola, nas costas (metal, tag 7): plaquinha de 5 x 12 mm pendurada."""
    lay = bm.faces.layers.int.get('peca')
    zt = z_gola(P, th) + P['alt_gola']
    topo = campo.ponto(th, zt - 0.003)
    fora = Vector((topo.x, topo.y - C_PESCOCO.y, 0)).normalized()
    antes = set(bm.faces)
    r = bmesh.ops.create_cube(bm, size=1.0)
    for v in r['verts']:
        x, y, z = v.co
        v.co = topo + Vector((x * 0.0050, 0, 0)) + fora * (0.0022 + (y + 0.5) * 0.0014) + Vector((0, 0, (z - 0.5) * 0.012))
    for f in bm.faces:
        if f not in antes: f[lay] = 7


# ------------------------------------------------------------------ PAETÊ: material procedural de assar
def cor_hex(h):
    import texturas as tx
    return tx.lin(h)


def material_paete(o, C):
    """C: dict(cor, claro, cetim, tam, incl, met). Escamas (Voronoi 3D) com cor/inclinação aleatória por paetê, ondas de
    paetê virado (ruído grande), domo em cada disco, fundo de tecido escuro entre eles; debrum/forro de cetim (tags 3/9/10 e
    atributo 'debrum' < larg); zíper invisível (costura das costas); metal (tag 7)."""
    import texturas as tx
    nome = 'assar_' + o.name
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.use_nodes = True; nt = m.node_tree
    nt.nodes.clear(); A = tx.N(nt)
    out = A.n('ShaderNodeOutputMaterial'); bsdf = A.n('ShaderNodeBsdfPrincipled'); A.l(bsdf.outputs[0], out.inputs[0])
    tc = A.n('ShaderNodeTexCoord'); obj = tc.outputs['Object']
    geo = A.n('ShaderNodeNewGeometry')
    tag = A.n('ShaderNodeAttribute', attribute_name='peca', attribute_type='GEOMETRY').outputs['Fac']
    dbr = A.n('ShaderNodeAttribute', attribute_name='debrum', attribute_type='GEOMETRY').outputs['Fac']
    sep = A.n('ShaderNodeSeparateXYZ'); A.l(obj, sep.inputs[0])
    tam = C.get('tam', 0.0036)
    vor = A.n('ShaderNodeTexVoronoi', voronoi_dimensions='3D', feature='F1', distance='EUCLIDEAN')
    vor.inputs['Scale'].default_value = 1.0 / tam; vor.inputs['Randomness'].default_value = 0.85
    A.l(obj, vor.inputs['Vector'])
    rnd = A.n('ShaderNodeSeparateColor'); A.l(vor.outputs['Color'], rnd.inputs[0])
    r1, r2, r3 = rnd.outputs[0], rnd.outputs[1], rnd.outputs[2]
    disco = A.math('LESS_THAN', vor.outputs['Distance'], C.get('raio', 0.56))           # paetê redondo
    esticar = A.n('ShaderNodeVectorMath', operation='MULTIPLY'); A.l(obj, esticar.inputs[0]); esticar.inputs[1].default_value = (1.0, 1.0, 0.45)
    ond = A.n('ShaderNodeTexNoise'); ond.inputs['Scale'].default_value = C.get('onda', 7.0); ond.inputs['Detail'].default_value = 4.0
    ond.inputs['Distortion'].default_value = 2.0; A.l(esticar.outputs[0], ond.inputs['Vector'])      # ondas de paetê virado
    vira = A.math('GREATER_THAN', A.math('ADD', ond.outputs['Fac'], A.math('MULTIPLY', A.math('SUBTRACT', r1, 0.5), 0.25)), 0.53)
    k = A.math('MULTIPLY_ADD', r2, C.get('var', 0.30), 1.0 - C.get('var', 0.30))
    escuro = tuple(x * 0.55 for x in C['cor'][:3]) + (1,)
    c_p = A.mix(A.math('MAXIMUM', vira, A.math('GREATER_THAN', r3, 0.88)), C['cor'], C['claro'])
    if C.get('iris'):                                   # paetê iridescente: parte dos paetês puxa para outro tom
        c_p = A.mix(A.math('GREATER_THAN', r3, 0.72), c_p, C['iris'])
    c_p = A.mix(A.math('SUBTRACT', 1.0, k), c_p, escuro)
    fundo = tuple(x * 0.70 for x in C['cor'][:3]) + (1,)
    cor = A.mix(disco, fundo, c_p)
    inc = A.n('ShaderNodeVectorMath', operation='SUBTRACT'); A.l(vor.outputs['Color'], inc.inputs[0]); inc.inputs[1].default_value = (0.5, 0.5, 0.5)
    inc_s = A.n('ShaderNodeVectorMath', operation='SCALE'); A.l(inc.outputs[0], inc_s.inputs[0]); inc_s.inputs['Scale'].default_value = C.get('incl', 0.9)
    pe = A.n('ShaderNodeVectorMath', operation='SCALE'); A.l(obj, pe.inputs[0]); pe.inputs['Scale'].default_value = 1.0 / tam
    dm = A.n('ShaderNodeVectorMath', operation='SUBTRACT'); A.l(pe.outputs[0], dm.inputs[0]); A.l(vor.outputs['Position'], dm.inputs[1])
    dm_s = A.n('ShaderNodeVectorMath', operation='SCALE'); A.l(dm.outputs[0], dm_s.inputs[0]); dm_s.inputs['Scale'].default_value = 0.55
    tot = A.n('ShaderNodeVectorMath', operation='ADD'); A.l(inc_s.outputs[0], tot.inputs[0]); A.l(dm_s.outputs[0], tot.inputs[1])
    vz = A.n('ShaderNodeVectorMath', operation='SCALE'); A.l(tot.outputs[0], vz.inputs[0]); A.l(disco, vz.inputs['Scale'])
    nn = A.n('ShaderNodeVectorMath', operation='ADD'); A.l(geo.outputs['Normal'], nn.inputs[0]); A.l(vz.outputs[0], nn.inputs[1])
    nrm = A.n('ShaderNodeVectorMath', operation='NORMALIZE'); A.l(nn.outputs[0], nrm.inputs[0])
    cet = A.math('LESS_THAN', dbr, C.get('larg', 0.005))
    for t in C.get('tags_cetim', (3, 9, 10)): cet = A.math('MAXIMUM', cet, tx._cmp2(A, tag, t))
    metal = tx._cmp2(A, tag, 7)
    ruc = A.n('ShaderNodeTexNoise'); ruc.inputs['Scale'].default_value = 60.0; A.l(obj, ruc.inputs['Vector'])
    c_cet = A.mix(A.math('MULTIPLY', ruc.outputs['Fac'], 0.35), C['cetim'], tuple(min(1, x * 1.25) for x in C['cetim'][:3]) + (1,))
    cor = A.mix(cet, cor, c_cet)
    cor = A.mix(metal, cor, C.get('metal_cor', tx.lin('#C8CACC')))
    if C.get('z_ziper'):
        zp = A.math('MULTIPLY', A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', sep.outputs['X']), 0.0012),
                                      A.math('GREATER_THAN', sep.outputs['Y'], 0.04)), A.math('GREATER_THAN', sep.outputs['Z'], C['z_ziper']))
        cor = A.mix(zp, cor, tuple(x * 0.3 for x in C['cetim'][:3]) + (1,))
    rug_p = A.math('MULTIPLY_ADD', r1, 0.14, C.get('rug', 0.16))
    rug = tx._sel(A, disco, 0.45, rug_p)
    rug = tx._sel(A, cet, rug, 0.34); rug = tx._sel(A, metal, rug, 0.25)
    met = tx._sel(A, disco, 0.4, C.get('met', 0.85))
    met = tx._sel(A, cet, met, 0.0); met = tx._sel(A, metal, met, 1.0)
    usa = A.math('MULTIPLY', A.math('SUBTRACT', 1.0, cet), A.math('SUBTRACT', 1.0, metal))
    mixn = A.n('ShaderNodeMix', data_type='VECTOR'); A.l(usa, mixn.inputs[0]); A.l(geo.outputs['Normal'], mixn.inputs[4]); A.l(nrm.outputs[0], mixn.inputs[5])
    A.l(cor, bsdf.inputs['Base Color']); A.l(rug, bsdf.inputs['Roughness']); A.l(met, bsdf.inputs['Metallic'])
    A.l(mixn.outputs[1], bsdf.inputs['Normal'])
    return m, cor, rug, met


def uv_map1(o, margem=0.012):
    """Como texturas.uv_map1, mas com folga maior entre as ilhas (com 0,004 a margem do bake (8 px) invadia a ilha
    vizinha e o debrum aparecia cortado em dente nas costuras do UV)."""
    me = o.data
    for uv in list(me.uv_layers):
        if uv.name == 'map1': me.uv_layers.remove(uv)
    uv = me.uv_layers.new(name='map1'); me.uv_layers.active = uv; uv.active_render = True
    for ob in bpy.context.view_layer.objects: ob.select_set(False)
    o.hide_viewport = False; o.select_set(True); bpy.context.view_layer.objects.active = o
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0],
                                               active_object=o, object=o, selected_objects=[o], selected_editable_objects=[o]):
                    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
                    bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=margem, area_weight=0.0,
                                             correct_aspect=True, scale_to_bounds=False)
                    bpy.ops.uv.pack_islands(rotate=True, margin=margem)
                    bpy.ops.object.mode_set(mode='OBJECT')
                return


def fazer_paete(nome, C):
    import texturas as tx
    o = bpy.data.objects[nome]
    for c in o.users_collection:
        lc = bpy.context.view_layer.layer_collection.children.get(c.name)
        if lc: lc.hide_viewport = False; lc.exclude = False
    o.hide_viewport = False; o.hide_render = False; o.hide_set(False)
    uv_map1(o)
    m, final, rug, met = material_paete(o, C)
    cfg = dict(mascara_r=[3, 9, 10], mascara_g=[7])
    s = tx.assar(o, m, final, rug, met, cfg)
    alb, nor, ms = tx.gravar(o, s, cfg)
    tx.material_final(o, alb, nor, ms)
    print(nome, 'paete ok', len(o.data.polygons), 'faces')


CORES = {   # (paetê, paetê virado/claro, cetim do debrum/forro)
    'roxo': ('#7A2BD0', '#B57CFF', '#8E55DA'), 'azul': ('#1E6CE8', '#6CB8FF', '#3A86E8'),
    'dourado': ('#C8962E', '#F5CF66', '#D4AE5A'), 'rosa': ('#E0207E', '#FF6FB8', '#EC5AA2'),
    'verde': ('#18A040', '#5EE07A', '#33AA55'), 'prata': ('#A8ADB2', '#E8ECF0', '#C4C8CC'),
    # conjunto 3 (paetê iridescente claro; cetim/organza das camadas)
    'top_rosa': ('#EE9CC6', '#FFE8F6', '#F8C8E0'), 'top_prata': ('#B2B6C0', '#F6F7FC', '#DADDE4'),
    'saia_prata': ('#A9ADB8', '#F2F4F8', '#BDBECE'), 'saia_rosa': ('#E35C9E', '#FFB4D8', '#F2A6C8'),
}


def cfg_cor(nome, **kw):
    a, b, c = CORES[nome]
    return dict(cor=cor_hex(a), claro=cor_hex(b), cetim=cor_hex(c), **kw)


# ------------------------------------------------------------------ CONJUNTO 3: cropped frente-única de paetê
CROPPED = dict(VESTIDO, z_min=0.905, z_max=1.215, z_hull=1.00, z_env=1.10, z_quadril=0.70, gode=0.0,
               folga=0.007, th_cava_frente=314.0, th_cava_costas=400.0, exp_cava=0.55, exp_costas=0.40,
               fenda_x=None, por_cima=[])


def contorno_cropped(campo, P, pb=0.004):
    zt = lambda th: z_gola(P, th) + P['alt_gola'] + (P.get('alt_gola_frente', P['alt_gola']) - P['alt_gola']) * max(0.0, -math.sin(th * GRAU)) ** 2
    hem = P['z_min']
    pts = polilinha(lambda t: (90.0 + 360.0 * t, hem), 0, 1, pb, campo)
    pts += polilinha(lambda t: (450.0, hem + (zt(450.0) - hem) * t), 0, 1, pb, campo)
    pts += polilinha(lambda t: (450.0 - 360.0 * t, zt(450.0 - 360.0 * t)), 0, 1, pb, campo)
    pts += polilinha(lambda t: (90.0, zt(90.0) + (hem - zt(90.0)) * t), 0, 1, pb, campo)
    return pts, cavas(campo, P, pb)


def montar_cropped(P=CROPPED):
    campo = Campo(P)
    cont, furos = contorno_cropped(campo, P)
    bm = malha_do_molde(campo, cont, furos, passo=0.0075)
    print('  molde:', len(bm.verts), 'vért', len(bm.faces), 'faces;', 'bordas', [len(l) for l in lacos_borda(bm)])
    alisar(bm, voltas=4, min_pele=P['min_pele'])
    acabar(bm)
    puxador_ziper(bm, campo, P)
    return bm, campo


# ------------------------------------------------------------------ CONJUNTO 3: saia curta de babados em camadas
SAIA = dict(z_min=0.600, z_max=0.880, z_hull=0.90, z_env=0.80, z_quadril=0.70, gode=0.0, folga=0.004, folga_gola=0.004,
            min_pele=0.004, z_gola_frente=2.0, z_gola_lados=2.0, z_gola_costas=2.0, z_cava=0.0,
            por_cima=['A3_Short_forro_rosa'],
            z_cos=(0.836, 0.868), abre=0.24,                    # A-line da saia (m de raio por m de altura)
            camadas=[(0.840, 0.772), (0.788, 0.722), (0.738, 0.672), (0.688, 0.612)],
            ondas=24, amp=(0.0015, 0.0085), franja_n=44, franja_larg=0.0042, franja_abaixo=0.016)


def _grade_anel(bm, f, nth, zs, tag, fechar=True):
    """Grade de quads em anel: f(th_graus, z) -> Vector. Devolve as fileiras de vértices."""
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    fil = [[bm.verts.new(f(360.0 * k / nth, z)) for k in range(nth)] for z in zs]
    for a, b in zip(fil[:-1], fil[1:]):
        for k in range(nth):
            j = (k + 1) % nth
            fc = bm.faces.new((a[j], a[k], b[k], b[j])); fc[lay] = tag
    return fil


def montar_saia(P=SAIA):
    campo = Campo(P)
    zc0, zc1 = P['z_cos']
    base = lambda th, z: campo.r_em(th, z)
    S = lambda th, z: base(th, z) + P['abre'] * max(0.0, zc0 - z)
    def ponto(th, z, r):
        a = th * GRAU; return Vector((r * math.cos(a), cy(z) + r * math.sin(a), z))
    bm = bmesh.new(); lay = bm.faces.layers.int.new('peca')
    # cós de elástico de cetim franzido (tag 3)
    zs = list(np.linspace(zc0, zc1, 7))
    fil = _grade_anel(bm, lambda th, z: ponto(th, z, base(th, z) + 0.0025 + 0.0011 * math.sin(math.radians(th) * 72)), 288, zs, 3)
    camisa.bainha(bm, fil[-1], comp=0.012, esp=0.0022); camisa.bainha(bm, fil[0], comp=0.006, esp=0.0022)
    raios = []
    nth = 210
    for i, (z0, z1) in enumerate(P['camadas']):
        fase = (i * 0.5) * 2 * math.pi / P['ondas']
        def r_c(th, z, i=i, z0=z0, z1=z1, fase=fase):
            t = (z0 - z) / (z0 - z1)
            amp = P['amp'][0] + (P['amp'][1] - P['amp'][0]) * t ** 1.3
            flare = 0.004 + 0.012 * t ** 1.5
            return S(th, z) - 0.006 + flare + amp * math.sin(math.radians(th) * P['ondas'] + fase) + 0.004 * i * 0
        raios.append(r_c)
        zs = list(np.linspace(z0, z1, 9))
        fil = _grade_anel(bm, lambda th, z, r_c=r_c: ponto(th, z, r_c(th, z)), nth, zs, 9)
        camisa.bainha(bm, fil[-1], comp=0.008, esp=0.0018)
    # franjas de paetê: tiras costuradas no alto de cada camada, por cima dela, pendendo abaixo da barra (tag 0)
    for i, (z0, z1) in enumerate(P['camadas']):
        nf = P['franja_n']; w = P['franja_larg']
        for k in range(nf):
            thc = 360.0 * (k + 0.5 * (i % 2)) / nf + 2.0 * math.sin(k * 1.7 + i)
            zf = z1 - P['franja_abaixo'] * (0.7 + 0.3 * math.sin(k * 2.3 + i))
            zz = list(np.linspace(z0 - 0.004, zf, 10))
            fil = []
            for z in zz:
                r_m = 0.0
                for dth in (-1, 0, 1):
                    th = thc + dth * w / 0.15 / GRAU * 0.5
                    rr = raios[i](th, max(z, z1)) + 0.0028
                    if i + 1 < len(raios) and z < P['camadas'][i + 1][0]: rr = max(rr, raios[i + 1](th, z) + 0.0028)
                    r_m = max(r_m, rr)
                dth = w / r_m / GRAU * 0.5
                fil.append([bm.verts.new(ponto(thc + s * dth, z, r_m)) for s in (-1, 1)])
            for a, b in zip(fil[:-1], fil[1:]):
                fc = bm.faces.new((a[0], a[1], b[1], b[0])); fc[lay] = 0
    ld = bm.verts.layers.float.new('debrum')
    for v in bm.verts: v[ld] = 1.0
    bm.normal_update()
    return bm, campo, raios


def conferir_camadas(raios, P, passo=2.0):
    """Menor folga (m) entre camadas vizinhas na faixa em que se sobrepõem (positiva = a de cima está por fora)."""
    pior = 1.0
    for i in range(len(raios) - 1):
        z0 = P['camadas'][i + 1][0]; z1 = P['camadas'][i][1]
        for z in np.linspace(z1, z0, 6):
            for th in np.arange(0, 360, passo):
                pior = min(pior, raios[i](th, z) - raios[i + 1](th, z))
    return pior


# ------------------------------------------------------------------ ACESSÓRIOS de membro (munhequeira, meião, luva/manga, polaina)
def osso(nome):
    a = bpy.data.objects['Esq_F']
    return a.matrix_world @ a.data.bones[nome].head_local


def eixo_membro(lado, a, b):
    """Eixo do membro (do osso a ao osso b), lado 1 = esquerdo do boneco (+x)."""
    pre = 'Left' if lado > 0 else 'Right'
    A_, B_ = osso(pre + a), osso(pre + b)
    return A_, (B_ - A_).normalized(), (B_ - A_).length


def base_eixo(ax):
    ref = Vector((0, 0, 1)) if abs(ax.z) < 0.9 else Vector((0, 1, 0))
    e1 = ax.cross(ref).normalized(); e2 = ax.cross(e1).normalized()
    return e1, e2


def raio_membro(corpo, A_, ax, L, s, nth, rmax=0.15):
    e1, e2 = base_eixo(ax); c = A_ + ax * (s * L); out = []
    for k in range(nth):
        a = 2 * math.pi * k / nth; d = e1 * math.cos(a) + e2 * math.sin(a)
        h = corpo.ray_cast(c, d, rmax)              # de dentro do membro para fora (de fora batia na outra perna)
        out.append((h[0] - c).dot(d) if h[0] is not None else np.nan)
    out = np.array(out)
    if np.isnan(out).all(): return np.full(nth, 0.03)
    ok = ~np.isnan(out); idx = np.arange(nth); io = idx[ok]
    return np.interp(idx, np.r_[io - nth, io, io + nth], np.r_[out[ok], out[ok], out[ok]])


def tubo_membro(lado, a, b, s0, s1, folga, nth=48, ns=16, extra=None, tag=0, alisar_s=3):
    """Tubo justo em volta do membro (pele + folga), da fração s0 a s1 do eixo a→b. extra(s, ang) -> m a mais no raio."""
    A_, ax, L = eixo_membro(lado, a, b); corpo = corpo_bvh(); e1, e2 = base_eixo(ax)
    ss = np.linspace(s0, s1, ns)
    R = np.array([raio_membro(corpo, A_, ax, L, s, nth) for s in ss])
    for _ in range(4):
        R = (np.roll(R, 1, 1) + 2 * R + np.roll(R, -1, 1)) / 4
    for _ in range(alisar_s):
        R[1:-1] = (R[:-2] + 2 * R[1:-1] + R[2:]) / 4
    bm = bmesh.new(); lay = bm.faces.layers.int.new('peca')
    fil = []
    for i, s in enumerate(ss):
        c = A_ + ax * (s * L); linha = []
        for k in range(nth):
            ang = 2 * math.pi * k / nth; d = e1 * math.cos(ang) + e2 * math.sin(ang)
            r = R[i, k] + folga + (extra(s, ang) if extra else 0.0)
            linha.append(bm.verts.new(c + d * r))
        fil.append(linha)
    for p, q in zip(fil[:-1], fil[1:]):
        for k in range(nth):
            j = (k + 1) % nth
            f = bm.faces.new((p[k], p[j], q[j], q[k])); f[lay] = tag
    # nada de pele atravessando: cada vértice e o meio de cada face a >= 0,8·folga da pele (o corpo é facetado)
    for _ in range(3):
        for v in bm.verts:
            h = corpo.find_nearest(v.co)
            if h[0] is None: continue
            nb = h[1] if h[1].dot(v.co - h[0]) >= 0 else -h[1]
            if (v.co - h[0]).dot(nb) < folga * 0.8: v.co = h[0] + nb * folga * 0.8
        for f in bm.faces:
            c = f.calc_center_median(); h = corpo.find_nearest(c)
            if h[0] is None: continue
            nb = h[1] if h[1].dot(c - h[0]) >= 0 else -h[1]
            falta = folga * 0.6 - (c - h[0]).dot(nb)
            if falta > 0:
                for v in f.verts: v.co += nb * falta
    bm.normal_update()
    fora = sum(1 for f in bm.faces if f.normal.dot(f.calc_center_median() - (A_ + ax * (ax.dot(f.calc_center_median() - A_)))) > 0)
    if fora < len(bm.faces) / 2: bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    bm.normal_update()
    return bm, fil


def munhequeira(lado):
    """Munhequeira de paetê (conjunto 2): 6 cm no punho, 5 mm solta, bordas de cetim."""
    bm, fil = tubo_membro(lado, 'ForeArmTwist1Bind', 'HandBind', 0.70, 1.02, 0.0050, nth=40, ns=12)
    atributo_debrum(bm)
    for l in lacos_borda(bm): camisa.bainha(bm, l, comp=0.008, esp=0.0025)
    return bm


def meiao(lado):
    """Meião branco até abaixo do joelho com 3 listras pretas (pintadas por altura), punho canelado dobrado."""
    bm, fil = tubo_membro(lado, 'LegTwist1Bind', 'FootBind', 0.08, 1.00, 0.0030, nth=48, ns=40)
    lay = bm.faces.layers.int.get('peca')
    atributo_debrum(bm)
    for l in lacos_borda(bm): camisa.bainha(bm, l, comp=0.010, esp=0.0020)
    return bm


def fazer_liso(nome, cfg, faixas=None):
    """Tecido liso (malha/cetim) pelo material aprovado do texturas.py + faixas horizontais por altura (meião):
    faixas = dict(cor, zs=[(z0, z1), ...], tags=(0,))."""
    import texturas as tx
    o = bpy.data.objects[nome]
    for c in o.users_collection:
        lc = bpy.context.view_layer.layer_collection.children.get(c.name)
        if lc: lc.hide_viewport = False; lc.exclude = False
    o.hide_viewport = False; o.hide_render = False; o.hide_set(False)
    uv_map1(o); tx.atributo_borda(o)
    m, final, rug, met = tx.material_assar(o, cfg)
    if faixas:
        A = tx.N(m.node_tree)
        tc = A.n('ShaderNodeTexCoord'); sp = A.n('ShaderNodeSeparateXYZ'); A.l(tc.outputs['Object'], sp.inputs[0])
        tag = [n for n in m.node_tree.nodes if n.type == 'ATTRIBUTE' and n.attribute_name == 'peca'][0].outputs['Fac']
        mk = A._val(0.0)
        for z0, z1 in faixas['zs']:
            mk = A.math('MAXIMUM', mk, A.math('MULTIPLY', A.math('GREATER_THAN', sp.outputs['Z'], z0), A.math('LESS_THAN', sp.outputs['Z'], z1)))
        ok = A._val(0.0)
        for t in faixas.get('tags', (0,)): ok = A.math('MAXIMUM', ok, tx._cmp2(A, tag, t))
        final = A.mix(A.math('MULTIPLY', mk, ok), final, faixas['cor'])
    s = tx.assar(o, m, final, rug, met, cfg)
    alb, nor, ms = tx.gravar(o, s, cfg)
    tx.material_final(o, alb, nor, ms)
    print(nome, 'liso ok', len(o.data.polygons), 'faces')


# ------------------------------------------------------------------ PEÇAS NOVAS (8, 10, 12, 13): legging, flare, ciclista, saias

def empurrar_pele(bm, folga, zmax=9.0, voltas=3):
    """Nada de pele atravessando: vértices e meio das faces a >= folga da pele (o corpo é facetado)."""
    corpo = corpo_bvh()
    for _ in range(voltas):
        for v in bm.verts:
            if v.co.z > zmax: continue
            h = corpo.find_nearest(v.co)
            if h[0] is None: continue
            nb = h[1] if h[1].dot(v.co - h[0]) >= 0 else -h[1]
            if (v.co - h[0]).dot(nb) < folga: v.co = h[0] + nb * folga
        for f in bm.faces:
            c = f.calc_center_median()
            if c.z > zmax: continue
            h = corpo.find_nearest(c)
            if h[0] is None: continue
            nb = h[1] if h[1].dot(c - h[0]) >= 0 else -h[1]
            falta = folga * 0.8 - (c - h[0]).dot(nb)
            if falta > 0:
                for v in f.verts: v.co += nb * falta


def aplainar_frente(bm, z0=0.60, z1=0.79, meia=0.085):
    """Jogo infantil: frente da virilha CHAPADA — em cada altura a frente (|x| < meia) vira um plano na profundidade do
    ponto mais à frente (as coxas vêm junto, nada de volume no meio); transição suave para os lados e para cima/baixo."""
    bm.normal_update()
    tot = sum(v.normal.dot(Vector((v.co.x, v.co.y - 0.03, 0))) for v in bm.verts if 0.70 < v.co.z < 0.80)
    sg = 1.0 if tot > 0 else -1.0                                # normais para fora?
    ny = {v: v.normal.y * sg for v in bm.verts}
    vs = [v for v in bm.verts if z0 - 0.04 < v.co.z < z1 + 0.04 and v.co.y < 0.03 and abs(v.co.x) < meia + 0.02
          and ny[v] < -0.35]                                     # só a superfície da FRENTE (nunca o fundo da virilha)
    import collections
    faixa = collections.defaultdict(list)
    for v in vs: faixa[round(v.co.z / 0.006)].append(v)
    alvo = {k: min(v.co.y for v in l if abs(v.co.x) < meia) for k, l in faixa.items() if any(abs(v.co.x) < meia for v in l)}
    ks = sorted(alvo); ys = [alvo[k] for k in ks]
    for _ in range(4): ys = [ys[0]] + [(ys[i - 1] + 2 * ys[i] + ys[i + 1]) / 4 for i in range(1, len(ys) - 1)] + [ys[-1]]
    for v in vs:
        yp = float(np.interp(v.co.z / 0.006, ks, ys))
        wx = min(1.0, max(0.0, (meia + 0.02 - abs(v.co.x)) / 0.035)); wx = wx * wx * (3 - 2 * wx)
        wz = min(1.0, max(0.0, (v.co.z - (z0 - 0.04)) / 0.04), max(0.0, ((z1 + 0.04) - v.co.z) / 0.04)); wz = wz * wz * (3 - 2 * wz)
        wn = min(1.0, max(0.0, (-ny[v] - 0.35) / 0.35))       # entrada suave onde a superfície vira para baixo
        if v.co.y > yp: v.co.y += (yp - v.co.y) * wx * wz * wn


def esticar_aneis(bm, z0, z1, tags=(0,), passo=0.003):
    """Malha justa não entra nas concavidades da barriga (umbigo, baixo-ventre): em cada faixa de altura a frente vai até a
    envoltória convexa do anel (o tecido esticado faz ponte), só para fora."""
    import collections
    lay = bm.faces.layers.int.get('peca')
    ok = {v for f in bm.faces if (lay is None or f[lay] in tags) for v in f.verts}
    faixa = collections.defaultdict(list)
    for v in bm.verts:
        if z0 <= v.co.z <= z1: faixa[round(v.co.z / passo)].append(v)
    n = 0
    for k, vs in faixa.items():
        if len(vs) < 8: continue
        pts = [(v.co.x, v.co.y - 0.03) for v in vs]
        hi = convex_hull_2d(pts); hp = np.array([pts[i] for i in hi])
        ang = np.arctan2(hp[:, 1], hp[:, 0]); o = np.argsort(ang); hp = hp[o]; ang = ang[o]
        for v in vs:
            if v not in ok or v.co.y > 0.03 or abs(v.co.x) > 0.11: continue
            d = np.array([v.co.x, v.co.y - 0.03]); r = np.linalg.norm(d)
            if r < 1e-6: continue
            a = np.arctan2(d[1], d[0]); j = np.searchsorted(ang, a) % len(ang); A_, B_ = hp[j - 1], hp[j]
            try: t, _ = np.linalg.solve(np.array([d / r, A_ - B_]).T, A_)
            except np.linalg.LinAlgError: continue
            if t > r + 1e-5:
                w = min(1.0, (z1 - v.co.z) / 0.01, (v.co.z - z0) / 0.03) if z1 - v.co.z < 0.01 or v.co.z - z0 < 0.03 else 1.0
                q = d / r * (r + (t - r) * max(0.0, w)); v.co.x, v.co.y = q[0], q[1] + 0.03; n += 1
    return n


LEGGING = dict(z_cos=0.862, folga=0.003, z_coxa=0.50, z_barra=0.070, r_coxa=0.052, r_barra=0.030, vao_entre_pernas=0.004,
               folga_pele=0.0035, cos=0.032)
FLARE = dict(LEGGING, z_cos=0.866, z_barra=0.030, z_joelho=0.45, flare=0.088, cos_v=(0.072, 0.040))   # cós em V (frente/lados)
CICLISTA = dict(LEGGING, z_cos=0.850, z_barra=0.540, cos=0.026)


def abrir_boca(bm, P):
    """Boca de sino abaixo do joelho (pelo eixo da perna): + flare·t^1.6 até a barra; o lado de dentro abre menos."""
    from calca import PERNA
    for v in bm.verts:
        z = v.co.z
        if z > P['z_joelho']: continue
        lado = 1 if v.co.x > 0 else -1; c = Vector((*PERNA[lado], z))
        d = Vector((v.co.x - c.x, v.co.y - c.y, 0)); r = d.length
        if r < 1e-6: continue
        d /= r
        t = (P['z_joelho'] - z) / (P['z_joelho'] - P['z_barra'])
        fator = 0.55 + 0.45 * min(1.0, max(0.0, (d.x * lado + 0.6) / 0.6))
        v.co = c + d * (r + P['flare'] * t ** 1.6 * fator)


def montar_legging(P=LEGGING, flare=False, cortar=None):
    """Legging justa (calça aprovada + apertada a folga_pele da pele em toda a perna), virilha lisa, cós de elástico largo
    (tag 3) e bainha na barra. flare=True: boca de sino. cortar=z: shortinho de ciclista (barra reta em z)."""
    import calca, jeans, shorts, bermuda
    bm = calca.base(P)
    jeans.apertar(bm, folga_coxa=P['folga_pele'], folga_joelho=P['folga_pele'], folga_barra=P['folga_pele'], z_ini=0.70)
    bermuda.separar_pernas(bm, folga=0.004)
    jeans.achatar_virilha(bm, min_pele=0.004)
    def peso(v):
        wx = max(0.0, 1 - abs(v.co.x) / 0.06); wz = max(0.0, 1 - abs(v.co.z - 0.665) / 0.07)
        return (wx * wx * (3 - 2 * wx)) * (wz * wz * (3 - 2 * wz))
    alisar(bm, voltas=40, min_pele=0.004, peso=0.5, filtro=lambda v: peso(v) > 0.05)
    empurrar_pele(bm, P['folga_pele'], zmax=0.80)
    aplainar_frente(bm)                                   # por último: só traz o pano para a frente (não atravessa)
    if flare: abrir_boca(bm, P)
    if cortar:
        Q = dict(P, z_entre=cortar, arco=0.0, arco_ang=58.0)
        shorts.cortar_pernas(bm, Q)
        shorts.alisar_faixa(bm, cortar - 0.01, cortar + 0.04, min_pele=0.003)
    print('  volume da virilha', round(jeans.volume_virilha(bm) * 1000, 1), 'mm')
    lay = bm.faces.layers.int.new('peca')
    Q = dict(P, z_cos=P['z_cos'], cos=P['cos'])
    shorts.cos_elastico(bm, Q, lay)
    for l in lacos_borda(bm):
        if sum(v.co.z for v in l) / len(l) > 0.75: continue
        for _ in range(8):
            cs = [v.co.copy() for v in l]; n = len(l)
            for i in range(n): l[i].co = (cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4
        zb = cortar if cortar else P['z_barra']
        for v in l: v.co.z = zb
        camisa.barra_horizontal(bm, l, esp=0.0020, fundo=0.016)
    zc = P['z_cos'] - P['cos']
    print('  barriga esticada (vértices):', esticar_aneis(bm, 0.70, zc - 0.002))
    alisar(bm, voltas=4, min_pele=0.003, peso=0.4, filtro=lambda v: 0.70 < v.co.z < zc - 0.004 and v.co.y < 0.03)
    if P.get('cos_v'):                                   # cós transpassado em V: tag 3 até a linha em V (frente), costura dura
        a_, b_ = P['cos_v']
        for f in bm.faces:
            c = f.calc_center_median()
            if f[lay] != 0 or c.z < 0.70: continue
            frente = max(0.0, -(c.y - 0.03)) / 0.10
            lim = P['z_cos'] - b_ - (a_ - b_) * max(0.0, 1 - abs(c.x) / 0.11) * min(1.0, frente * 1.5)
            if c.z > lim: f[lay] = 3
    return bm


PREGAS = dict(z_min=0.580, z_max=0.900, z_hull=0.95, z_env=0.80, z_quadril=0.70, gode=0.0, folga=0.004, folga_gola=0.004,
              min_pele=0.004, z_gola_frente=2.0, z_gola_lados=2.0, z_gola_costas=2.0, z_cava=0.0, por_cima=[],
              z_cos=(0.800, 0.872), z_barra=0.600, abre=0.42, pregas=34, fundo=(0.0015, 0.0105))


def montar_saia_pregas(P=PREGAS):
    """Saia plissada de tricô (10): cós canelado largo (tag 3) e pregas faca (dente de serra no raio) que abrem até a barra."""
    campo = Campo(P)
    zc0, zc1 = P['z_cos']
    def ponto(th, z, r):
        a = th * GRAU; return Vector((r * math.cos(a), cy(z) + r * math.sin(a), z))
    bm = bmesh.new(); lay = bm.faces.layers.int.new('peca')
    fil = _grade_anel(bm, lambda th, z: ponto(th, z, campo.r_em(th, z) + 0.0025), 240, list(np.linspace(zc0, zc1, 10)), 3)
    camisa.bainha(bm, fil[-1], comp=0.012, esp=0.0025)
    n = P['pregas']
    def r_s(th, z):
        t = max(0.0, (zc0 - z) / (zc0 - P['z_barra']))
        u = (th * n / 360.0) % 1.0
        dente = (u / 0.82) if u < 0.82 else (1 - u) / 0.18          # prega faca: sobe devagar, dobra rápido
        dente = dente * dente * (3 - 2 * dente)
        prof = P['fundo'][0] + (P['fundo'][1] - P['fundo'][0]) * t ** 1.2
        if z > zc0: return campo.r_em(th, z) + 0.0010                # costura escondida por baixo do cós
        return campo.r_em(th, zc0) + 0.0035 + P['abre'] * (zc0 - z) * (0.6 + 0.4 * t) + prof * dente
    fil = _grade_anel(bm, lambda th, z: ponto(th, z, r_s(th, z)), n * 10, list(np.linspace(zc0 + 0.010, P['z_barra'], 17)), 0)
    camisa.bainha(bm, fil[-1], comp=0.012, esp=0.0025)
    corpo = corpo_bvh(); pior = min(((v.co - corpo.find_nearest(v.co)[0]).length for v in bm.verts if v.co.z > 0.70), default=1)
    print('  saia plissada: menor distância à pele antes', round(pior * 1000, 1), 'mm')
    empurrar_pele(bm, 0.004)
    ld = bm.verts.layers.float.new('debrum')
    for v in bm.verts: v[ld] = 1.0
    bm.normal_update()
    return bm, campo


SAIA_LEG = dict(SAIA, z_min=0.640, z_max=0.900, por_cima=['A13_Legging_preto'], z_cos=(0.832, 0.862), abre=0.30,
                camadas=[(0.836, 0.760), (0.782, 0.700)], ondas=14, amp=(0.0015, 0.010), franja_n=0)


def luva_manga(lado):
    """Manga solta/luva de braço de paetê (conjunto 3): do meio do antebraço até o dorso da mão, 6 mm solta."""
    bm, fil = tubo_membro(lado, 'ForeArmTwist1Bind', 'HandBind', 0.22, 1.10, 0.0060, nth=44, ns=22, alisar_s=6)
    atributo_debrum(bm)
    for l in lacos_borda(bm): camisa.bainha(bm, l, comp=0.008, esp=0.0025)
    return bm


def polaina(lado, camadas=((0.20, 0.42), (0.39, 0.61), (0.58, 0.80), (0.77, 1.00)), ondas=16, amp=(0.002, 0.010)):
    """Polaina de babados de organza (conjunto 3): 4 camadas franzidas em volta da canela, cada uma abrindo até a barra
    e a de cima por fora da de baixo. Frações do eixo joelho → tornozelo."""
    A_, ax, L = eixo_membro(lado, 'LegTwist1Bind', 'FootBind'); corpo = corpo_bvh(); e1, e2 = base_eixo(ax)
    nth = 128
    ss = np.linspace(0.15, 1.0, 30)
    R = np.array([raio_membro(corpo, A_, ax, L, s, nth) for s in ss])
    for _ in range(6): R = (np.roll(R, 1, 1) + 2 * R + np.roll(R, -1, 1)) / 4
    Rm = R.max(axis=0)                                        # tubo reto (a polaina não marca a canela)
    for _ in range(10): Rm = (np.roll(Rm, 1) + 2 * Rm + np.roll(Rm, -1)) / 4
    bm = bmesh.new(); lay = bm.faces.layers.int.new('peca')
    n = len(camadas)
    for i, (s0, s1) in enumerate(camadas):
        fase = i * math.pi / ondas
        fil = []
        for s in np.linspace(s0, s1, 9):
            t = (s - s0) / (s1 - s0); c = A_ + ax * (s * L); linha = []
            for k in range(nth):
                ang = 2 * math.pi * k / nth; d = e1 * math.cos(ang) + e2 * math.sin(ang)
                dentro = max(0.0, -d.x * lado)                     # lado de dentro (entre as pernas) abre bem menos
                k_ = 1.0 - 0.65 * dentro ** 0.7
                r = Rm[k] + 0.0075 + k_ * (0.022 * t ** 1.2 + (amp[0] + (amp[1] - amp[0]) * t ** 1.3) * math.sin(ang * ondas + fase))
                linha.append(bm.verts.new(c + d * r))
            fil.append(linha)
        for p, q in zip(fil[:-1], fil[1:]):
            for k in range(nth):
                j = (k + 1) % nth
                f = bm.faces.new((p[k], p[j], q[j], q[k])); f[lay] = 9
        camisa.bainha(bm, fil[-1], comp=0.006, esp=0.0016)
    bm.normal_update()
    ld = bm.verts.layers.float.new('debrum')
    for v in bm.verts: v[ld] = 1.0
    return bm
