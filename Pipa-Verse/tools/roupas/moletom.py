# 29/10/2026 — moletons (Quebrada Store) pelo método das fardas: casca na guia LT2 (camada de jaqueta do Genies), corpo e
# manga assentados num moletom do catálogo do mesmo avatar (Ref_sweater / Ref_track / Ref_hoodie) + 1,5 mm, manga até o
# punho, abaixo da referência o corpo cai reto até o quadril; punho e barra de ribana (franzidos, mais justos).
import bmesh, numpy as np
from mathutils import Vector
import camisa
from camisa import bvh_de, eixo_braco, braco, lacos_borda, corpo_bvh

MANGA_FIM = 0.385          # m do ombro (ArmTwist1) até a boca do punho, ao longo do braço (pulso a 0,408)


def base(P):
    me = camisa.malha_suave(P.get('guia', 'LT2_guide'), 1)
    bm = bmesh.new(); bm.from_mesh(me); camisa.bpy.data.meshes.remove(me)
    lt1 = bvh_de('LT1_guide')
    for lado in (1, -1):                                   # corta a manga no punho
        S, ax, L = eixo_braco(lado)
        geo = [v for v in bm.verts if v.co.x * lado > 0.17]
        ed = [e for e in bm.edges if all(v.co.x * lado > 0.17 for v in e.verts)]
        fc = [f for f in bm.faces if all(v.co.x * lado > 0.17 for v in f.verts)]
        bmesh.ops.bisect_plane(bm, geom=geo + ed + fc, plane_co=Vector(S + ax * P['manga_fim']), plane_no=Vector(ax), clear_outer=True)
    if P.get('ref') is None:                               # malha justa (gola alta de tricô): LT1 + folga pela normal
        bm.normal_update()
        for v in bm.verts:
            if v.co.z > 1.105: continue
            v.co = v.co + v.normal * P.get('folga', 0.003)
    ref = bvh_de(P['ref']) if P.get('ref') else None; z_ref = P.get('z_ref', 0.8)
    for v in (bm.verts if ref else []):                    # assenta na referência (+ folga); abaixo dela, reto
        if v.co.z > 1.105: continue
        q = v.co.copy(); baixo = q.z < z_ref
        if baixo: q.z = z_ref
        h = ref.find_nearest(q)
        if h[0] is None or (h[0] - q).length > 0.06: continue
        b = braco(np.array(h[0]))
        if b is not None:
            S, ax, L = eixo_braco(b[0]); fora = h[0] - Vector(S + ax * b[1])
        else:
            fora = Vector((h[0].x, h[0].y - 0.03, 0))
        nn = h[1] if h[1].dot(fora) > 0 else -h[1]
        alvo = h[0] + nn * P.get('folga', 0.0015)
        if baixo: alvo.z = v.co.z
        t_ = 1.0 if v.co.z < 1.08 else (1.105 - v.co.z) / 0.025
        v.co = v.co.lerp(alvo, t_)
    for v in bm.verts:
        if v.is_boundary and v.co.z < 0.75: v.co.z = min(v.co.z, P['z_barra'] - 0.012)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, P['z_barra']), plane_no=(0, 0, 1), clear_inner=True)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=0.0015)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0008)
    longas = [e for e in bm.edges if e.calc_length() > 0.016 and all(v.co.z < P['z_barra'] + 0.03 for v in e.verts)]
    for e in longas:
        n = int(e.calc_length() / 0.012)
        if n >= 1: bmesh.ops.subdivide_edges(bm, edges=[e], cuts=n, use_grid_fill=False)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4], quad_method='BEAUTY', ngon_method='BEAUTY')
    bmesh.ops.join_triangles(bm, faces=bm.faces[:], angle_face_threshold=0.6, angle_shape_threshold=0.9)
    bm.normal_update()
    for v in bm.verts:                                     # nunca a menos de min_lt1 da LT1 (veste por cima da camiseta)
        if v.is_boundary and v.co.z > 1.1: continue
        hit = lt1.find_nearest(v.co)
        if hit[0] is not None:
            d = (v.co - hit[0]).dot(hit[1])
            if d < P['min_lt1']: v.co = v.co + hit[1] * (P['min_lt1'] - d)
    for _ in range(P.get('alisar', 8)):
        novos = {}
        for v in bm.verts:
            if v.is_boundary: continue
            viz = [e.other_vert(v).co for e in v.link_edges]
            novos[v] = v.co * 0.5 + sum(viz, Vector()) / len(viz) * 0.5
        for v, c in novos.items(): v.co = c
    return bm


def franzir_punho(bm, P, comp=0.055, raio_fim=None):
    """Ribana do punho: os últimos 'comp' da manga apertam até o raio do pulso + folga (a ribana segura o moletom)."""
    corpo = corpo_bvh()
    for lado in (1, -1):
        S, ax, L = eixo_braco(lado); s_fim = P['manga_fim']
        for v in bm.verts:
            p = np.array(v.co); b = braco(p, 0.12)
            if b is None or b[0] != lado or b[1] < s_fim - comp - 0.04: continue
            s = b[1]; c = S + ax * s; d = p - c; d = d - ax * (d @ ax); r = np.linalg.norm(d)
            if r < 1e-6: continue
            d /= r
            h = corpo.ray_cast(Vector(c + d * 0.2), Vector(-d), 0.25)
            r_pele = (np.array(h[0]) - c) @ d if h[0] is not None else r * 0.6
            alvo = r_pele + P.get('folga_punho', 0.006)
            w = min(1.0, max(0.0, (s - (s_fim - comp - 0.04)) / 0.04))
            w = w * w * (3 - 2 * w)
            if r > alvo: v.co = Vector(c + d * (r + (alvo - r) * w))


def franzir_barra(bm, P, comp=0.060):
    """Ribana da barra: os últimos 'comp' do corpo apertam no quadril (folga 'folga_barra' do corpo)."""
    corpo = corpo_bvh(); z0 = P['z_barra']
    for v in bm.verts:
        if v.co.z > z0 + comp + 0.03 or braco(np.array(v.co)) is not None: continue
        c = Vector((0.0, 0.025, v.co.z)); d = Vector((v.co.x, v.co.y - 0.025, 0)); r = d.length
        if r < 1e-6: continue
        d /= r
        h = corpo.ray_cast(c + d * 0.4, -d, 0.45)
        if h[0] is None: continue
        r_pele = (h[0] - c).dot(d); alvo = r_pele + P.get('folga_barra', 0.010)
        w = min(1.0, max(0.0, (z0 + comp + 0.03 - v.co.z) / 0.03)); w = w * w * (3 - 2 * w)
        if r > alvo: v.co = c + d * (r + (alvo - r) * w)


def marcar(bm, cond, tag):
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    for f in bm.faces:
        if f[lay] == 0 and cond(f.calc_center_median()): f[lay] = tag


def faixas_ribana(bm, P):
    """Faces da ribana viram tag 11 (punho) e 12 (barra) — para a textura de canelado."""
    def no_punho(c):
        b = braco(np.array(c), 0.12); return b is not None and b[1] > P['manga_fim'] - P.get('punho', 0.055)
    marcar(bm, no_punho, 11)
    marcar(bm, lambda c: c.z < P['z_barra'] + P.get('barra', 0.060) and braco(np.array(c)) is None, 12)


CARECA = dict(ref='Ref_sweater_F_0_roupa', z_ref=0.795, folga_barra=0.018, manga_fim=MANGA_FIM, z_barra=0.690, min_lt1=0.008, folga=0.0025,
              z_gola_frente=1.146, z_gola_lados=1.174, z_gola_costas=1.172, folga_pescoco=0.007, alt_gola=0.018,
              esp_gola=0.0035, pique=0.0, pique_ang=6.0, min_corpo=0.009)
GOLA_ALTA = dict(CARECA, guia='LT1_guide', ref=None, folga=0.0035, min_lt1=0.003, folga_punho=0.004, folga_barra=0.006, z_barra=0.685, alt_gola=0.060, folga_pescoco=0.004,
                 z_gola_frente=1.150, z_gola_lados=1.170, z_gola_costas=1.168, min_corpo=0.006)
MEIO_ZIPER = dict(CARECA, alt_gola=0.048, folga_pescoco=0.010,
                  z_gola_frente=1.150, z_gola_lados=1.172, z_gola_costas=1.170)
for _P in (CARECA, GOLA_ALTA, MEIO_ZIPER): _P['manga'] = MANGA_FIM / 0.2071     # camisa.* mede a manga em braços (ombro→cotovelo)


def montar(P, ziper=False):
    import camiseta, detalhes as dt
    bm = base(P)
    camisa.endireitar_boca(bm, P, trecho=0.05)
    lay = bm.faces.layers.int.new('peca')
    franzir_punho(bm, P); franzir_barra(bm, P)
    # aresta com 3+ faces (herdada da referência na axila): tira a face menor
    for e in [e for e in bm.edges if len(e.link_faces) > 2]:
        if e.is_valid and len(e.link_faces) > 2:
            bmesh.ops.delete(bm, geom=[min(e.link_faces, key=lambda f: f.calc_area())], context='FACES')
    # nunca menos de 3 mm do corpo em lugar nenhum (manga justa da gola alta deixava a pele aparecer)
    corpo = corpo_bvh(); bm.normal_update()
    for v in bm.verts:
        h = corpo.find_nearest(v.co)
        if h[0] is not None:
            d = (v.co - h[0]).dot(h[1])
            if d < P.get('min_pele', 0.003): v.co = h[0] + h[1] * P.get('min_pele', 0.003)
    camiseta.gola_careca(bm, P)
    camiseta.alisar_ombro(bm, P, z0=0.98)
    for l in lacos_borda(bm):
        if sum(v.co.z for v in l) / len(l) < 0.9: camisa.barra_horizontal(bm, l, esp=0.0035, fundo=0.020, tag=12)
    camisa.barra_manga(bm, P, esp=0.0035, fundo=0.020, punho=0.003, fora=0.0005)
    faixas_ribana(bm, P)
    if ziper:      # meio zíper: cadarço (tag 1) + dentes (tag 7) do alto da gola até 0,985 m, e o puxador
        def so_tags(tags):
            t = bmesh.new(); m = {}
            for f in bm.faces:
                if f[lay] not in tags: continue
                vv = []
                for v in f.verts:
                    if v not in m: m[v] = t.verts.new(v.co)
                    vv.append(m[v])
                try: t.faces.new(vv)
                except ValueError: pass
            r = dt.bvh(t); t.free(); return r
        alvo = so_tags({0, 9})
        z1 = max(v.co.z for f in bm.faces if f[lay] == 9 for v in f.verts if abs(v.co.x) < 0.01) - 0.004
        O, D = dt.frente(-0.009, 0.009, 0.985, z1, 4, 40); dt.grade(bm, alvo, O, D, eleva=0.0010, tag=1)
        fita = so_tags({1})
        O, D = dt.frente(-0.0035, 0.0035, 0.985, z1, 3, 40); dt.grade(bm, fita, O, D, eleva=0.0012, tag=7)
        dent = so_tags({7})
        h = dent.ray_cast(Vector((0, -0.4, z1 - 0.012)), Vector((0, 1, 0)), 1.0)
        if h[0] is not None:           # puxador: plaquinha 8 x 22 mm pendurada
            p0 = h[0] + Vector((0, -0.0025, 0))
            dt.tubo(bm, [p0, p0 + Vector((0, -0.002, -0.022))], 0.0035, seg=8, tag=7)
    for _ in range(5):                 # sem aresta com 3+ faces no fim (axila herdada da referência)
        ruins = [e for e in bm.edges if len(e.link_faces) > 2]
        if not ruins: break
        for e in ruins:
            if e.is_valid and len(e.link_faces) > 2:
                fs = sorted(e.link_faces, key=lambda f: f.calc_area())
                print('  aresta 3 faces em', tuple(round(c, 3) for c in e.verts[0].co), [len(f.verts) for f in fs])
                bmesh.ops.delete(bm, geom=fs[:len(fs) - 2], context='FACES')
    return bm


# ---- capuz abaixado (como o moletom com capuz do catálogo): funil em volta do pescoço, alto atrás, abrindo para fora,
#      bordas descendo em V e se cruzando na frente; borda de cima dobrada e forro por dentro
C_Y = 0.056


def capuz(bm, P, tag=9):
    import camiseta
    from camisa import raio_pescoco
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    laco, corpo = camiseta.decote(bm, P)
    n = len(laco); A = [camiseta._ang(v.co) for v in laco]; frente = 1.5 * np.pi

    def da(a): return abs((a - frente + np.pi) % (2 * np.pi) - np.pi)          # 0 na frente, pi atrás

    def H(a):
        x = min(1.0, da(a) / P.get('capuz_abre', 1.25)); x = x * x * (3 - 2 * x)
        return P.get('capuz_frente', 0.022) + (P.get('capuz_alto', 0.115) - P.get('capuz_frente', 0.022)) * x

    def folga(t): return P['folga_pescoco'] + P.get('capuz_abre_fora', 0.045) * t ** 1.4
    zb = [camisa.z_base(P, a) for a in A]

    def ponto(i, t, extra=0.0):
        a = A[i]; z = zb[i] + H(a) * t
        p, d = raio_pescoco(corpo, a, min(z, 1.27)); r = (Vector((p.x, p.y, 0)) - Vector((0, C_Y, 0))).length
        return Vector((0, C_Y, z)) + d * (r + folga(t) + extra)
    esp = P.get('capuz_esp', 0.004)
    fileiras = [laco]
    for t in (0.2, 0.4, 0.6, 0.8, 1.0):
        fileiras.append([bm.verts.new(ponto(i, t)) for i in range(n)])
    for phi in (np.pi / 3, 2 * np.pi / 3, np.pi):
        fileiras.append([bm.verts.new(ponto(i, 1.0, -esp / 2 * (1 - np.cos(phi))) + Vector((0, 0, esp / 2 * np.sin(phi)))) for i in range(n)])
    for t in (0.75, 0.5, 0.25, 0.04):
        fileiras.append([bm.verts.new(ponto(i, t, -esp)) for i in range(n)])
    for a_, b_ in zip(fileiras[:-1], fileiras[1:]):
        for i in range(n):
            j = (i + 1) % n
            try:
                f = bm.faces.new((a_[i], a_[j], b_[j], b_[i])); f[lay] = tag
            except ValueError:
                pass
    for i in range(n):
        e = bm.edges.get((laco[i], laco[(i + 1) % n]))
        if e: e.smooth = False
    return fileiras


def cordoes(bm, P, tag=8):
    """Cordões do capuz: saem da frente do decote (ilhoses), caem 16 cm com ponteira."""
    import detalhes as dt
    from mathutils.bvhtree import BVHTree
    sup = BVHTree.FromBMesh(bm)                    # o cordão cai encostado no moletom (29/10: ficava solto no ar)
    def encosta(p, folga=0.0032):
        h = sup.ray_cast(Vector((p.x, -0.5, p.z)), Vector((0, 1, 0)), 1.0)
        return Vector((p.x, h[0].y - folga, p.z)) if h[0] is not None else p
    for lado in (1, -1):
        x = lado * 0.028; z0 = camisa.z_base(P, 1.5 * np.pi + lado * 0.35) + 0.008
        p0 = Vector((x, -0.075, z0))
        pts = [encosta(p0 + Vector((lado * 0.002 * k / 6, 0, -0.026 * k))) for k in range(7)]
        dt.tubo(bm, pts, 0.0028, seg=8, tag=tag)
        dt.tubo(bm, [pts[-1], pts[-1] + Vector((0, -0.0006, -0.022))], 0.0034, seg=8, tag=7)


# 29/10 (Eduardo: "golas ridículas" e a barra tem que ser igual às outras blusas): mesma base/barra do careca e do
# meio zíper (Ref_sweater); capuz DEITADO nas costas (capuz_deitado), não mais o funil em pé
CAPUZ = dict(CARECA, folga_pescoco=0.010, z_gola_frente=1.100, z_gola_lados=1.170, z_gola_costas=1.165)


def capuz_deitado(bm, P, tag=9):
    """Capuz abaixado como na roupa de verdade: sobe pouco em volta do pescoço (1,5–2,5 cm), dobra para fora e DEITA
    sobre o moletom — pendurado ~20 cm nas costas, poucos cm nos ombros, chegando em V na frente. Duas camadas (tecido e
    forro), a de baixo sempre por cima do moletom; ponta do capuz redonda."""
    import camiseta
    from camisa import raio_pescoco
    from mathutils.bvhtree import BVHTree
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    corpo_roupa = BVHTree.FromBMesh(bm)                       # o próprio moletom (o capuz deita nele)
    laco, corpo = camiseta.decote(bm, P)
    n = len(laco); A = [camiseta._ang(v.co) for v in laco]; frente = 1.5 * np.pi

    def da(a): return abs((a - frente + np.pi) % (2 * np.pi) - np.pi)          # 0 na frente, pi atrás

    def suave(x): x = min(1.0, max(0.0, x)); return x * x * (3 - 2 * x)
    # 29/10 v2: deita só nas COSTAS (lados contornam o pescoço, frente é só a borda em V) — v1 virou gola de marinheiro
    # v3: ponta do capuz em U (não em V), volume de 4 cm nas costas, frente só uma borda fina
    # v4 (29/10: "corcunda" nas costas): capuz rente às costas — pé de 2 cm atrás, volume máx. 6 mm
    def alto(a): return 0.009 + 0.011 * suave((da(a) - 0.5) / 1.5)            # pé do capuz em volta do pescoço
    def cai(a): return 0.005 + 0.012 * suave((da(a) - 0.5) / 1.0) + 0.185 * suave((da(a) - 1.85) / 0.75)   # quanto deita
    def volume(a, t): return 0.006 * suave((da(a) - 1.95) / 0.7) * np.sin(np.pi * min(1.0, t * 1.05)) ** 0.8
    zb = [camisa.z_base(P, a) for a in A]
    ESP = 0.0045; NK = 9
    def deitado(i, t, extra):
        """Ponto a fração t do comprimento deitado, por cima do moletom (raio horizontal no ângulo da costura)."""
        a0 = A[i]; w = suave((da(a0) - 1.5) / 0.9)               # nas costas o capuz deitado abre para os lados
        a = a0 + (a0 - 0.5 * np.pi) * 0.9 * w * min(1.0, t * 1.6)
        d = Vector((np.cos(a), np.sin(a), 0)); z = zb[i] + alto(a0) - cai(a0) * t - 0.004 * t
        o = Vector((0, C_Y, z)) + d * 0.45
        h = corpo_roupa.ray_cast(o, -d, 0.6)
        if h[0] is None or z > zb[i] - 0.004:             # acima da costura não há moletom: segue o pescoço
            p, dd = raio_pescoco(corpo, a0, min(z, 1.25)); d = dd; r = (Vector((p.x, p.y, 0)) - Vector((0, C_Y, 0))).length
            base_p = Vector((0, C_Y, z)) + d * (r + P['folga_pescoco'])
        else:
            base_p = h[0]
        return base_p + d * (0.004 + volume(a0, t) + extra)
    fil_fora, fil_dentro = [], []
    for k in range(NK + 1):
        t = k / NK
        fil_fora.append([deitado(i, t, ESP) for i in range(n)])
        fil_dentro.append([deitado(i, t, 0.0) for i in range(n)])
    # pé: da costura sobe junto ao pescoço até a dobra; a dobra é redonda e vira para fora (camada de cima)
    pe = []
    for t in (0.5, 1.0):
        lin = []
        for i in range(n):
            a = A[i]; p, d = raio_pescoco(corpo, a, zb[i] + alto(a) * t)
            r = (Vector((p.x, p.y, 0)) - Vector((0, C_Y, 0))).length
            lin.append(Vector((0, C_Y, zb[i] + alto(a) * t)) + d * (r + P['folga_pescoco'] + 0.002 * t))
        pe.append(lin)
    dobra = []
    for phi in (np.pi / 4, np.pi / 2, 3 * np.pi / 4):
        lin = []
        for i in range(n):
            a = A[i]; d = Vector((np.cos(a), np.sin(a), 0))
            c = pe[-1][i] + d * (ESP * 0.9); lin.append(c + d * (-ESP * 0.9 * np.cos(phi)) + Vector((0, 0, ESP * 1.1 * np.sin(phi))))
        dobra.append(lin)
    # caminho do perfil: costura -> pé -> dobra -> camada de fora deitada -> ponta redonda -> camada de baixo voltando
    ponta = []
    for phi in (np.pi / 3, 2 * np.pi / 3):
        ponta.append([fil_fora[-1][i].lerp(fil_dentro[-1][i], 0.5 - 0.5 * np.cos(phi)) + Vector((0, 0, -0.004 * np.sin(phi))) for i in range(n)])
    linhas = [[v.co.copy() for v in laco]] + pe + dobra + fil_fora[1:] + ponta + fil_dentro[::-1][:-1]
    for lin in linhas[1:]:                                    # cada fileira lisa ao longo do contorno (sem pontas no V)
        for _ in range(6):
            cs = [p.copy() for p in lin]
            for i in range(n): lin[i] = (cs[i - 2] + cs[i - 1] * 2 + cs[i] * 2 + cs[(i + 1) % n] * 2 + cs[(i + 2) % n]) / 8
    vs = [laco] + [[bm.verts.new(p) for p in lin] for lin in linhas[1:]]
    for a_, b_ in zip(vs[:-1], vs[1:]):
        for i in range(n):
            j = (i + 1) % n
            try:
                f = bm.faces.new((a_[i], a_[j], b_[j], b_[i])); f[lay] = tag
            except ValueError:
                pass
    for i in range(n):
        e = bm.edges.get((laco[i], laco[(i + 1) % n]))
        if e: e.smooth = False
    return vs
BOMBER = dict(CARECA, z_barra=0.700, folga=0.004, folga_barra=0.006, folga_punho=0.005, alt_gola=0.034,
              folga_pescoco=0.012, esp_gola=0.004)
for _P in (CAPUZ, BOMBER): _P['manga'] = MANGA_FIM / 0.2071


def _so_tags(bm, tags):
    import detalhes as dt
    lay = bm.faces.layers.int.get('peca'); t = bmesh.new(); m = {}
    for f in bm.faces:
        if f[lay] not in tags: continue
        vv = []
        for v in f.verts:
            if v not in m: m[v] = t.verts.new(v.co)
            vv.append(m[v])
        try:
            t.faces.new(vv)
        except ValueError:
            pass
    r = dt.bvh(t); t.free(); return r


def _limpar(bm):
    for _ in range(5):
        ruins = [e for e in bm.edges if len(e.link_faces) > 2]
        if not ruins: break
        for e in ruins:
            if e.is_valid and len(e.link_faces) > 2:
                fs = sorted(e.link_faces, key=lambda f: f.calc_area())
                bmesh.ops.delete(bm, geom=fs[:len(fs) - 2], context='FACES')


def _pele(bm, P):
    corpo = corpo_bvh(); bm.normal_update()
    for v in bm.verts:
        h = corpo.find_nearest(v.co)
        if h[0] is not None and (v.co - h[0]).dot(h[1]) < P.get('min_pele', 0.003): v.co = h[0] + h[1] * P.get('min_pele', 0.003)


def _comum(bm, P):
    camisa.endireitar_boca(bm, P, trecho=0.05)
    bm.faces.layers.int.new('peca')
    franzir_punho(bm, P); franzir_barra(bm, P)
    _limpar(bm); _pele(bm, P)


def _acabar(bm, P):
    import camiseta
    camiseta.alisar_ombro(bm, P, z0=0.98)
    for l in lacos_borda(bm):
        if sum(v.co.z for v in l) / len(l) < 0.9: camisa.barra_horizontal(bm, l, esp=0.0035, fundo=0.020, tag=12)
    camisa.barra_manga(bm, P, esp=0.0035, fundo=0.020, punho=0.003, fora=0.0005)
    faixas_ribana(bm, P)


def _ziper(bm, P, z0, z1, base_tags):
    import detalhes as dt
    O, D = dt.frente(-0.010, 0.010, z0, z1, 4, 60); dt.grade(bm, _so_tags(bm, base_tags), O, D, eleva=0.0016, tag=1)
    O, D = dt.frente(-0.0038, 0.0038, z0, z1, 3, 60); dt.grade(bm, _so_tags(bm, {1}), O, D, eleva=0.0012, tag=7)


def montar_capuz(P=CAPUZ, ziper=False, bolso='inteiro', com_cordao=True):
    import detalhes as dt
    bm = base(P); _comum(bm, P)
    capuz_deitado(bm, P)
    _acabar(bm, P)
    alvo = _so_tags(bm, {0})
    zb = P['z_barra']
    if bolso == 'inteiro':             # canguru: painel 24 x 16 cm, entradas inclinadas dos lados
        O, D = dt.frente(-0.120, 0.120, zb + 0.062, zb + 0.220, 30, 20)
        for i, col in enumerate(O):
            lado = abs(2 * i / (len(O) - 1) - 1)
            if lado > 0.8:
                for j, o in enumerate(col):
                    v = j / (len(col) - 1); o.z = zb + 0.062 + 0.158 * v * (1 - (lado - 0.8) / 0.2 * 0.45)
        dt.grade(bm, alvo, O, D, eleva=0.0030, tag=3)
    elif bolso == 'dividido':          # zíper: dois bolsos (11 x 15 cm), um de cada lado do zíper
        for x0, x1 in ((0.016, 0.125), (-0.125, -0.016)):
            O, D = dt.frente(x0, x1, zb + 0.062, zb + 0.210, 16, 18)
            dt.grade(bm, alvo, O, D, eleva=0.0028, tag=3)
    if ziper:
        lay_ = bm.faces.layers.int.get('peca')        # topo real do tecido no meio da frente (29/10: o zíper parava 4 cm abaixo)
        z1 = max(v.co.z for f in bm.faces if f[lay_] in (0, 9) for v in f.verts if abs(v.co.x) < 0.008 and v.co.y < 0) - 0.003
        _ziper(bm, P, zb - 0.002, z1, {0, 3, 9, 12})
    if com_cordao: cordoes(bm, P)          # o vermelho (Puma x Ferrari) não tem cordão aparente
    _limpar(bm)
    return bm


def montar_bomber(P=BOMBER):
    import detalhes as dt, camiseta
    bm = base(P); _comum(bm, P)
    camiseta.gola_careca(bm, P)
    _acabar(bm, P)
    lay = bm.faces.layers.int.get('peca'); zb = P['z_barra']
    for x0, x1, s in ((0.050, 0.150, 1), (-0.150, -0.050, -1)):     # lapelas de bolso inclinadas (13 x 3,5 cm)
        O, D = dt.frente(x0, x1, zb + 0.115, zb + 0.150, 14, 6)
        for i, col in enumerate(O):
            u = i / (len(O) - 1); k = u if s > 0 else 1 - u
            for o in col: o.z -= 0.030 * (k - 0.5)
        dt.grade(bm, _so_tags(bm, {0}), O, D, eleva=0.0022, tag=4)
    z1 = max(v.co.z for f in bm.faces if f[lay] == 9 for v in f.verts if abs(v.co.x) < 0.01) - 0.003
    _ziper(bm, P, zb - 0.002, z1, {0, 9, 12})
    _limpar(bm)
    return bm
