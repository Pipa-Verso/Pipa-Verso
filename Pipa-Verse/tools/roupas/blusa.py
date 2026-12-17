# 30/10/2026 — blusa feminina dos conjuntos Jotaz (baby look sublimada): justa, manga curta com debrum de ribana de contraste,
# gola V com debrum (ponta em meia-esquadria), barra no alto do quadril. Molde: "lilac crop top" do catálogo (ombro, cava,
# busto e manga na medida do corpo da menina); abaixo dele o tecido acompanha cintura e quadril com folga pequena.
import bpy, bmesh, numpy as np
from mathutils import Vector
import camisa, camiseta
from camisa import lacos_borda, corpo_bvh, C_PESCOCO

BABY = dict(camiseta.BASICA, ref='Ref_babylook_F_0_roupa', z_barra_ref=0.912, manga=0.50, manga_reta=False, z_barra=0.815,
            min_lt1=0.004, min_corpo=0.005, alisar=6,
            folga_cintura=0.010, folga_quadril=0.010,      # folga sobre a pele abaixo do molde
            v_fundo=1.062, v_lado_x=0.058, v_lado_z=1.165,  # gola V: ponta (z) e onde o V encontra o decote (x, z)
            debrum=0.011, esp_debrum=0.0024, punho=0.012,
            z_gola_lados=1.182, z_gola_costas=1.174)   # gola rente ao pescoço nos lados (por cima do trapézio)


def cintura(bm, P):
    """Abaixo do molde (barra do crop top), o tecido assenta na pele com folga (baby look acinturada)."""
    corpo = corpo_bvh(); zr = P['z_barra_ref']
    for v in bm.verts:
        z = v.co.z
        if z > zr + 0.03: continue
        h = corpo.find_nearest(v.co)
        if h[0] is None: continue
        t = min(1.0, max(0.0, (0.86 - z) / 0.10))
        folga = P['folga_cintura'] + (P['folga_quadril'] - P['folga_cintura']) * t
        alvo = h[0] + h[1] * folga; alvo.z = v.co.z          # só na horizontal: as fileiras (e a barra) ficam retas
        w = min(1.0, (zr + 0.03 - z) / 0.05); w = w * w * (3 - 2 * w)
        v.co = v.co.lerp(alvo, w)
    for _ in range(8):                                      # sem calombo da pele (umbigo, costela): tecido liso
        novos = {}
        for v in bm.verts:
            if v.is_boundary or v.co.z > zr + 0.02: continue
            viz = [e.other_vert(v).co for e in v.link_edges]
            novos[v] = v.co.lerp(sum(viz, Vector()) / len(viz), 0.5)
        for v, c in novos.items():
            h = corpo.find_nearest(c)
            if h[0] is not None and (c - h[0]).dot(h[1]) < P['folga_quadril'] * 0.7: c = h[0] + h[1] * P['folga_quadril'] * 0.7
            v.co = c
    # regra do Genies (como camisa.base): peça de cima sempre >= 4 mm POR FORA da guia LB1 (cobre o cós de qualquer calça/short)
    lb1 = camisa.bvh_de('LB1_guide'); bm.normal_update()
    for v in bm.verts:
        if not (0.60 < v.co.z < 0.89): continue
        h2 = lb1.find_nearest(v.co)
        if h2[0] is not None and (v.co - h2[0]).dot(h2[1]) < 0.004: v.co = h2[0] + h2[1] * 0.004
    vs = [v for v in bm.verts if 0.76 < v.co.z < 0.96 and not v.is_boundary]     # transição sem degrau
    for _ in range(14):
        novos = {v: v.co.lerp(sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges), 0.5) for v in vs}
        for v, c in novos.items():
            c.z = v.co.z
            if 0.60 < c.z < 0.89:
                h2 = lb1.find_nearest(c)
                if h2[0] is not None and (c - h2[0]).dot(h2[1]) < 0.004: c = h2[0] + h2[1] * 0.004
            v.co = c


def gola_v(bm, P):
    """Decote redondo no pescoço (como a camiseta) e o V da frente cortado por dois planos verticais à profundidade do corpo."""
    laco, corpo = camiseta.decote(bm, P)
    A = Vector((0.0, -0.2, P['v_fundo']))
    # 1º corta no meio da frente (x = 0): nenhuma face atravessa o eixo e a ponta do V fica num vértice só
    geo_f = [f for f in bm.faces if f.calc_center_median().y < C_PESCOCO.y - 0.01 and f.calc_center_median().z > P['v_fundo'] - 0.03
             and abs(f.calc_center_median().x) < 0.03]
    geo_v = list({v for f in geo_f for v in f.verts}); geo_e = list({e for f in geo_f for e in f.edges})
    bmesh.ops.bisect_plane(bm, geom=geo_v + geo_e + geo_f, plane_co=Vector((0, 0, 0)), plane_no=Vector((1, 0, 0)))
    for lado in (1, -1):
        B = Vector((lado * P['v_lado_x'], -0.2, P['v_lado_z'] + 0.02))
        n = (B - A).cross(Vector((0, 1, 0))).normalized()
        if n.z < 0: n = -n                                  # lado de cima do plano = fora (decote)
        geo_f = [f for f in bm.faces if f.calc_center_median().y < C_PESCOCO.y - 0.01 and f.calc_center_median().x * lado > 0
                 and f.calc_center_median().z > P['v_fundo'] - 0.03]
        geo_v = list({v for f in geo_f for v in f.verts}); geo_e = list({e for f in geo_f for e in f.edges})
        bmesh.ops.bisect_plane(bm, geom=geo_v + geo_e + geo_f, plane_co=A, plane_no=n, clear_outer=True)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0008)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=0.0012)
    # borda do V: segmentos de ~6 mm, retos, sobre o corpo (a mín. min_corpo da pele)
    gola = max((l for l in lacos_borda(bm) if max(v.co.z for v in l) > 1.1), key=len)
    # a borda da frente assenta nas duas retas do V (sobrava uma fresta de 7 mm abaixo da reta perto da ponta)
    incl = (P['v_lado_z'] + 0.02 - P['v_fundo']) / P['v_lado_x']
    for v in gola:
        if v.co.y < C_PESCOCO.y - 0.02 and v.co.z < P['v_lado_z'] - 0.005:
            v.co.z = P['v_fundo'] + incl * abs(v.co.x)
    bmesh.ops.remove_doubles(bm, verts=gola, dist=0.0015)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=0.0008)
    gola = max((l for l in lacos_borda(bm) if max(v.co.z for v in l) > 1.1), key=len)
    # alisa a região do V (até 2,5 cm da borda): a borda fica nas retas, a profundidade se acomoda ao tecido em volta
    def na_reta(v): return v.co.y < C_PESCOCO.y - 0.02 and v.co.z < P['v_lado_z'] - 0.005
    perto = [v for v in bm.verts if v.co.y < C_PESCOCO.y - 0.02 and v.co.z > P['v_fundo'] - 0.03 and v.co.z < P['v_lado_z'] + 0.01
             and abs(v.co.z - (P['v_fundo'] + incl * abs(v.co.x))) < 0.040 * (1 + incl)]
    for _ in range(30):
        novos = {}
        for v in perto:
            viz = [e.other_vert(v).co for e in v.link_edges]
            novos[v] = v.co.lerp(sum(viz, Vector()) / len(viz), 0.5)
        for v, c in novos.items():
            if v.is_boundary:
                if not na_reta(v): continue
                c.x = v.co.x if abs(v.co.x) < 1e-5 else c.x; c.z = P['v_fundo'] + incl * abs(c.x)
            v.co = c
    for v in gola:
        h = corpo.find_nearest(v.co)
        if h[0] is not None and (v.co - h[0]).dot(h[1]) < P['min_corpo']: v.co = h[0] + h[1] * P['min_corpo']
    return gola


def debrum(bm, laco, larg, esp, tag, fora=0.0012, quinas=()):
    """Debrum de ribana costurado na borda: 'larg' por fora sobre o tecido (a 'fora' dele), volta redonda de 'esp' na beira e
    'larg' por dentro. Direção para o tecido = normal × tangente; nas quinas (V) em meia-esquadria."""
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    bm.normal_update(); n = len(laco)
    fechado = any(e.other_vert(laco[0]) == laco[-1] for e in laco[0].link_edges)
    N = []
    for v in laco:
        nn = Vector()
        for f in v.link_faces: nn += f.normal
        N.append(nn.normalized())
    D = []
    for i, v in enumerate(laco):
        dentro = [e.other_vert(v).co for e in v.link_edges if not e.is_boundary]
        ref = (sum(dentro, Vector()) / len(dentro) - v.co) if dentro else Vector((0, 0, -1))
        lados = []
        for j in (i - 1, (i + 1) % n):
            t = (laco[j].co - v.co); t = t - N[i] * t.dot(N[i])
            if t.length < 1e-7: continue
            d = N[i].cross(t.normalized())
            if d.dot(ref) < 0: d = -d
            lados.append(d)
        d = sum(lados, Vector()).normalized()
        k = 1.0
        if len(lados) == 2 and i in quinas:
            c = max(0.25, lados[0].dot(d)); k = 1.0 / c          # meia-esquadria
        D.append((d, k))
    fileiras = [[bm.verts.new(v.co + D[i][0] * larg * D[i][1] - N[i] * 0.0002) for i, v in enumerate(laco)],
                [bm.verts.new(v.co + D[i][0] * larg * D[i][1] + N[i] * fora) for i, v in enumerate(laco)],
                [bm.verts.new(v.co + D[i][0] * esp * 0.5 + N[i] * fora) for i, v in enumerate(laco)]]
    for phi in (np.pi / 4, np.pi / 2, 3 * np.pi / 4, np.pi):
        fileiras.append([bm.verts.new(v.co + D[i][0] * (esp * 0.5 - esp * 0.5 * np.sin(phi)) + N[i] * (fora - esp * 0.5 + esp * 0.5 * np.cos(phi)))
                         for i, v in enumerate(laco)])
    fileiras.append([bm.verts.new(v.co + D[i][0] * larg * D[i][1] + N[i] * (fora - esp)) for i, v in enumerate(laco)])
    novas = []
    for a, b in zip(fileiras[:-1], fileiras[1:]):
        for i in range(n if fechado else n - 1):
            j = (i + 1) % n
            try: f = bm.faces.new((a[i], a[j], b[j], b[i])); f[lay] = tag; novas.append(f)
            except ValueError: pass
    for i in range(n if fechado else n - 1):                 # costura do debrum: aresta dura
        e = bm.edges.get((fileiras[1][i], fileiras[1][(i + 1) % n]))
        if e: e.smooth = False
    return novas


def montar(P=BABY):
    bm = camisa.base(P)
    camisa.endireitar_boca(bm, P, trecho=0.040)
    cintura(bm, P)
    lay = bm.faces.layers.int.new('peca')
    gola = gola_v(bm, P)
    camiseta.alisar_ombro(bm, P)
    gola = max((l for l in lacos_borda(bm) if max(v.co.z for v in l) > 1.1), key=len)
    from mathutils.bvhtree import BVHTree
    pts, fixas = curva_gola_medida(P, corpo_bvh(), BVHTree.FromBMesh(bm)); ponta = 0
    assentar_em_ordem(gola, pts)
    # o tecido em volta desce suave até a borda assentada (senão a tira fica numa valeta de 3 mm nos ombros)
    from mathutils.kdtree import KDTree
    kd = KDTree(len(pts)); [kd.insert(p, i) for i, p in enumerate(pts)]; kd.balance()
    perto = [v for v in bm.verts if not v.is_boundary and kd.find(v.co)[2] < 0.025]
    corpo = corpo_bvh()
    for _ in range(15):
        novos = {}
        for v in perto:
            viz = [e.other_vert(v).co for e in v.link_edges]
            novos[v] = v.co.lerp(sum(viz, Vector()) / len(viz), 0.5)
        for v, c in novos.items():
            h = corpo.find_nearest(c)
            if h[0] is not None and (c - h[0]).dot(h[1]) < P['min_corpo']: c = h[0] + h[1] * P['min_corpo']
            v.co = c
    # 30/10: o debrum da gola é PINTADO pela distância à borda (texturas: 'debrum_gola'); aqui só a espessura da borda (bainha
    # dobrada para dentro, tag 9 = cor do debrum). Tira sobreposta brigava com o tecido nos ombros (rosa atravessando o preto).
    # malha mais fina perto da gola (a beirada pintada do debrum sai lisa, não poligonal)
    from mathutils.kdtree import KDTree as _KD
    kdp = _KD(len(pts)); [kdp.insert(p, i) for i, p in enumerate(pts)]; kdp.balance()
    for _ in range(2):
        ed = [e for e in bm.edges if all(kdp.find(v.co)[2] < 0.028 for v in e.verts) and e.calc_length() > 0.004]
        bmesh.ops.subdivide_edges(bm, edges=ed, cuts=1, use_grid_fill=True)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    gola = max((l for l in lacos_borda(bm) if max(v.co.z for v in l) > 1.1), key=len)
    bainha_gola(bm, gola, comp=0.010, esp=0.0022, tag=9)
    # 'gola' = distância em linha reta até a curva da gola (pinta o debrum com beirada lisa; a distância pela malha serrilhava)
    from mathutils.geometry import intersect_point_line
    lg = bm.verts.layers.float.get('debrum') or bm.verts.layers.float.new('debrum')
    segs = list(zip(pts, pts[1:] + pts[:1]))
    for v in bm.verts:
        _, i, d0 = kdp.find(v.co)
        if d0 > 0.04: v[lg] = 1.0; continue
        best = d0
        for a_, b_ in segs[max(0, i - 3):i + 3] + ([segs[-1]] if i < 3 else []):
            q, t = intersect_point_line(v.co, a_, b_); t = min(1.0, max(0.0, t)); best = min(best, (a_.lerp(b_, t) - v.co).length)
        v[lg] = best
    for l in lacos_borda(bm):
        z = sum(v.co.z for v in l) / len(l)
        if z < 0.9:
            for _ in range(8):                               # borda nivelada e sem serrilhado antes da bainha
                cs = [v.co.copy() for v in l]; n = len(l)
                for i in range(n): l[i].co = (cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4
            for v in l: v.co.z = P['z_barra']
            camisa.barra_horizontal(bm, l, esp=0.0022, fundo=0.018)
    camisa.barra_manga(bm, P, esp=0.0040, fundo=0.018, punho=P['punho'], fora=0.0016)   # debrum de ribana (tag 11)
    print('tecido afundado sob o punho:', afundar_sob(bm, {11}))
    return bm


def reamostrar(pts, passo, fechado=True):
    """Polilinha com pontos a cada 'passo' (comprimento de arco)."""
    P = [Vector(p) for p in pts] + ([Vector(pts[0])] if fechado else [])
    L = [0.0]
    for a, b in zip(P[:-1], P[1:]): L.append(L[-1] + (b - a).length)
    n = max(2, int(round(L[-1] / passo)))
    out = []; k = 0
    for i in range(n if fechado else n + 1):
        s = L[-1] * i / n
        while k < len(L) - 2 and L[k + 1] < s: k += 1
        t = (s - L[k]) / max(1e-9, L[k + 1] - L[k]); out.append(P[k].lerp(P[k + 1], t))
    return out


def debrum_curva(bm, pts, tecido, larg, esp, tag, quinas=(), fora=0.0012, fechado=True, borda=None, fixas=None, ref_fn=None, corpo=None):
    """Debrum como tira própria sobre a curva 'pts' (borda do tecido, já limpa): 'larg' por fora sobre o tecido, volta redonda
    de 'esp' cobrindo a borda crua e 'larg' por dentro. 'tecido' = BVH da peça (normais e lado do tecido). Quinas em meia-esquadria."""
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    n = len(pts); N = []; D = []
    for p in pts:
        h = tecido.find_nearest(p); nn = h[1].copy()
        if nn.dot(Vector((p.x, p.y - 0.03, 0))) < 0: nn = -nn          # para fora do corpo
        N.append(nn)
    for _ in range(6):                                                    # normais lisas (o tecido é facetado)
        N = [(N[i - 1] + N[i] * 2 + N[(i + 1) % n]).normalized() for i in range(n)]
    # lado do tecido: da borda original (vértices de 'borda') para os vizinhos de dentro dela
    from mathutils.kdtree import KDTree
    R = []
    if ref_fn: R = [ref_fn(p) for p in pts]
    else:
        kd = KDTree(len(borda)); [kd.insert(v.co, i) for i, v in enumerate(borda)]; kd.balance()
    for p in (pts if not ref_fn else []):
        v = borda[kd.find(p)[1]]
        dentro = [e.other_vert(v).co for e in v.link_edges if not e.is_boundary]
        R.append((sum(dentro, Vector()) / len(dentro) - v.co) if dentro else Vector((0, 0, -1)))
    for i, p in enumerate(pts):
        lados = []
        for j in ((i - 1) % n, (i + 1) % n) if fechado else [j for j in (i - 1, i + 1) if 0 <= j < n]:
            t = pts[j] - p; t = t - N[i] * t.dot(N[i])
            if t.length < 1e-7: continue
            d = N[i].cross(t.normalized())
            if d.dot(R[i]) < 0: d = -d                                     # o lado com tecido
            lados.append(d)
        d = sum(lados, Vector()).normalized(); k = 1.0
        if i in quinas and len(lados) == 2: k = 1.0 / max(0.3, lados[0].dot(d))
        D.append((d, k))
    fixas = fixas or {}
    for i, (d, k) in fixas.items():
        d = d - N[i] * d.dot(N[i]); D[i] = (d.normalized(), k)
    quinas = set(quinas) | set(fixas)
    # continuidade (uma direção virada vira aba) e direções alisadas ao longo da curva; as quinas ficam como estão
    # (o lado do pano vem de R em cada ponto; nada de encadear a escolha de um ponto para o outro)
    for _ in range(6):
        novo = list(D)
        for i in range(n):
            if i in quinas or (not fechado and i in (0, n - 1)): continue
            a_, b_ = D[(i - 1) % n][0], D[(i + 1) % n][0]
            if (i - 1) % n in quinas: a_ = D[i][0]
            if (i + 1) % n in quinas: b_ = D[i][0]
            d = (a_ + D[i][0] * 2 + b_); d = d - N[i] * d.dot(N[i]); novo[i] = (d.normalized(), D[i][1])
        D = novo
    global DBG
    DBG = [(i, pts[i].copy(), N[i].copy(), D[i][0].copy(), R[i].copy() if R else None) for i in (0, 3, 8, 15, n - 8)]
    if corpo is not None:                      # distância do pano à pele na borda (alisada): a tira anda paralela à PELE
        OFF = []
        for p in pts:
            h = corpo.find_nearest(p); OFF.append((p - h[0]).length if h[0] is not None else 0.006)
        for _ in range(8): OFF = [(OFF[i - 1] + OFF[i] * 2 + OFF[(i + 1) % n]) / 4 for i in range(n)]
        globals()['_OFF'] = (pts, OFF)
    def fileira(dl, dn):                       # assentada na superfície do tecido (acompanha a curvatura do pano)
        if corpo is not None:
            out = []
            for i in range(n):
                q = pts[i] + D[i][0] * dl * D[i][1]; h = corpo.find_nearest(q)
                nb = h[1] if h[1].dot(q - h[0]) >= 0 else -h[1]
                out.append(bm.verts.new(h[0] + nb * (OFF[i] + dn)))
            return out
        out = []
        for i in range(n):
            q = pts[i] + D[i][0] * dl * D[i][1]
            h = tecido.find_nearest(q)
            if h[0] is not None and (h[0] - q).length < 0.02:
                nn = h[1] if h[1].dot(N[i]) > 0 else -h[1]; q = h[0] + nn * dn
            else: q = q + N[i] * dn
            out.append(bm.verts.new(q))
        return out
    fileiras = [fileira(larg, -0.0004), fileira(larg, fora), fileira(esp * 0.5, fora)]
    for phi in (np.pi / 4, np.pi / 2, 3 * np.pi / 4, np.pi):
        fileiras.append([bm.verts.new(pts[i] + D[i][0] * (esp * 0.5 - esp * 0.5 * np.sin(phi) - esp * 0.5) * D[i][1]
                                      + N[i] * (fora - esp * 0.5 + esp * 0.5 * np.cos(phi))) for i in range(n)])
    fileiras.append(fileira(larg, fora - esp))
    for a, b in zip(fileiras[:-1], fileiras[1:]):
        for i in range(n if fechado else n - 1):
            j = (i + 1) % n
            try: f = bm.faces.new((a[i], a[j], b[j], b[i])); f[lay] = tag
            except ValueError: pass
    for i in range(n if fechado else n - 1):
        e = bm.edges.get((fileiras[1][i], fileiras[1][(i + 1) % n]))
        if e: e.smooth = False


def curva_gola(gola, P):
    """Curva limpa da gola: as duas retas do V (ponta exata) e o resto da borda reamostrado; devolve (pontos, índice da ponta)."""
    ponta = min(range(len(gola)), key=lambda i: gola[i].co.z)
    pts = [v.co.copy() for v in gola[ponta:] + gola[:ponta]]          # começa na ponta
    pts[0].x = 0.0
    out = reamostrar(pts, 0.004)
    for _ in range(14):                                             # tira o serrilhado e arredonda o encontro do V com a gola; a ponta fica parada
        out = [out[0]] + [(out[i - 1] + out[i] * 2 + out[(i + 1) % len(out)]) / 4 for i in range(1, len(out))]
    return out, 0


def curva_gola_medida(P, corpo, tecido, passo=0.004):
    """Curva da gola por medida (30/10): anel do pescoço pelo ângulo (como a gola careca aprovada: raio do pescoço na altura
    z_base + folga) nas costas e nos lados; na frente as duas retas do V até a ponta exata. Começa na ponta (índice 0)."""
    incl = (P['v_lado_z'] + 0.02 - P['v_fundo']) / P['v_lado_x']
    zV = lambda x: P['v_fundo'] + incl * abs(x)
    # anel denso pelo ângulo; o raio (do centro do pescoço) é alisado em função do ângulo: tira o facetado sem encolher
    A = np.linspace(0, 2 * np.pi, 721)[:-1]
    raio = []
    for a in A:
        p, d = camisa.raio_pescoco(corpo, a, camisa.z_base(P, a)); raio.append(Vector((p.x, p.y - C_PESCOCO.y, 0)).length)
    raio = np.array(raio)                     # mediana (tira o pulo pescoço/trapézio sem encolher) + média curta
    raio = np.array([np.median(np.take(raio, range(i - 5, i + 6), mode='wrap')) for i in range(len(raio))])
    raio = np.array([np.mean(np.take(raio, range(i - 3, i + 4), mode='wrap')) for i in range(len(raio))])
    R = [Vector((np.cos(a) * (r + P['folga_pescoco']), C_PESCOCO.y + np.sin(a) * (r + P['folga_pescoco']), camisa.z_base(P, a))) for a, r in zip(A, raio)]
    abaixo = [r.y < C_PESCOCO.y and zV(r.x) < r.z for r in R]          # dentro do V (frente, abaixo do anel)
    fora = [R[i] for i in range(len(R)) if not abaixo[i]]
    i_dir = min((i for i in range(len(R)) if abaixo[i]), key=lambda i: -R[i].x)   # meeting +x
    i_esq = min((i for i in range(len(R)) if abaixo[i]), key=lambda i: R[i].x)    # meeting -x
    Mx, Me = R[i_dir], R[i_esq]
    # anel das costas: de Mx (lado +x) dando a volta por trás até Me
    def andar(passo_k):                         # do encontro +x pelo lado de fora do V até a outra reta
        k = i_dir; out = []
        while len(out) < len(R):
            k = (k + passo_k) % len(R)
            if abaixo[k]: break
            out.append(R[k])
        return out
    costas = max(andar(1), andar(-1), key=len)
    def reta(a, b):
        n = max(2, int((b - a).length / passo)); return [a.lerp(b, t / n) for t in range(n)]
    ponta = Vector((0.0, 0.0, P['v_fundo']))
    def no_peito(p):                           # profundidade do próprio tecido, medida 6 mm para o lado do pano
        sx = 1 if p.x > 0 else -1
        for dx in (0.006, 0.010, 0.016):
            h = tecido.ray_cast(Vector((p.x + sx * dx, -0.5, p.z + dx * 0.3)), Vector((0, 1, 0)), 1.0)
            if h[0] is not None: return Vector((p.x, h[0].y, p.z))
        h = corpo.ray_cast(Vector((p.x, -0.5, p.z)), Vector((0, 1, 0)), 1.0)
        return Vector((p.x, h[0].y - P['min_corpo'] - 0.004, p.z)) if h[0] is not None else p
    def casar(lst, M, fim):                    # profundidade converge para a do anel no encontro (sem degrau)
        n_ = len(lst); yf = no_peito(M).y; out = []
        for k, q in enumerate(lst):
            t = k / max(1, n_ - 1) if fim else 1 - k / max(1, n_ - 1)
            w = min(1.0, max(0.0, (t - 0.6) / 0.4)); w = w * w * (3 - 2 * w)
            out.append(Vector((q.x, q.y + w * (M.y - yf), q.z)))
        return out
    lado_d = casar([no_peito(p) for p in reta(ponta, Mx)], Mx, True)
    lado_e = casar([no_peito(p) for p in reta(Me, ponta)], Me, False)
    pts = lado_d + reamostrar(costas, passo, fechado=False) + lado_e
    nd, ne = len(lado_d), len(lado_e)
    # encontros do V com o anel arredondados (raio ~3 cm); a ponta, as retas e o resto do anel não mudam
    for _ in range(10):
        pts = [pts[0]] + [(pts[i - 1] + pts[i] * 2 + pts[(i + 1) % len(pts)]) / 4 for i in range(1, len(pts))]
    W = [max(0.0, 1 - min((p - Mx).length, (p - Me).length) / 0.030) for p in pts]
    for _ in range(40):
        q = list(pts)
        for i in range(1, len(pts)):
            if W[i] <= 0: continue
            q[i] = pts[i].lerp((pts[i - 1] + pts[i] * 2 + pts[(i + 1) % len(pts)]) / 4, W[i])
        pts = q
    # direção do debrum nas retas do V (para o pano, perpendicular à reta no plano xz) e meia-esquadria exata na ponta
    fixas = {0: (Vector((0, 0, -1)), float(np.sqrt(1 + incl * incl)))}
    for i in range(1, int(nd * 0.75)): fixas[i] = (Vector((incl, 0, -1)).normalized(), 1.0)
    for i in range(1, int(ne * 0.75)): fixas[len(pts) - i] = (Vector((-incl, 0, -1)).normalized(), 1.0)
    return pts, fixas


def assentar_borda(bm, laco, pts):
    """A borda do tecido vai para a curva (ponto mais perto da polilinha): nada sobra para dentro do decote além do debrum."""
    from mathutils.geometry import intersect_point_line
    segs = list(zip(pts, pts[1:] + pts[:1]))
    for v in laco:
        melhor = None
        for a, b in segs:
            q, t = intersect_point_line(v.co, a, b); t = min(1.0, max(0.0, t)); q = a.lerp(b, t)
            d = (q - v.co).length
            if melhor is None or d < melhor[0]: melhor = (d, q)
        v.co = melhor[1]


def afundar_sob(bm, tags, folga=0.0010, alcance=0.006):
    """Tecido (tag 0) debaixo de uma tira (debrum/punho: 'tags') fica sempre 'folga' abaixo dela: nada de rosa atravessando o preto."""
    from mathutils.bvhtree import BVHTree
    lay = bm.faces.layers.int.get('peca')
    tira = bmesh.new(); m = {}
    for f in bm.faces:
        if f[lay] not in tags: continue
        vv = []
        for v in f.verts:
            if v not in m: m[v] = tira.verts.new(v.co)
            vv.append(m[v])
        try: tira.faces.new(vv)
        except ValueError: pass
    B = BVHTree.FromBMesh(tira); tira.free()
    corpo = corpo_bvh(); movidos = 0
    tecido = {v for f in bm.faces if f[lay] == 0 for v in f.verts}
    for v in tecido:
        h = corpo.find_nearest(v.co)
        if h[0] is None: continue
        n = h[1] if h[1].dot(v.co - h[0]) >= 0 else -h[1]
        # tira por fora do tecido? (raio para fora) e tecido por fora da tira? (raio para dentro)
        fora = B.ray_cast(v.co - n * 0.0001, n, alcance)
        dentro = B.ray_cast(v.co + n * 0.0001, -n, alcance)
        alvo = None
        if dentro[0] is not None: alvo = dentro[0] - n * folga                       # tecido passou por cima da tira
        elif fora[0] is not None and fora[3] < folga: alvo = fora[0] - n * folga     # encostado demais
        if alvo is not None: v.co = alvo; movidos += 1
    return movidos


def limitar_sob_gola(bm, P, folga=0.0008):
    """Tecido até debrum+5 mm da borda da gola: distância à pele <= a da tira - folga (medido pela pele, como a tira)."""
    from mathutils.kdtree import KDTree
    pts, OFF = globals()['_OFF']
    kd = KDTree(len(pts)); [kd.insert(p, i) for i, p in enumerate(pts)]; kd.balance()
    lay = bm.faces.layers.int.get('peca'); corpo = corpo_bvh(); n = 0
    tecido = {v for f in bm.faces if f[lay] == 0 for v in f.verts}
    for v in tecido:
        _, i, d = kd.find(v.co)
        if d > P['debrum'] + 0.005: continue
        h = corpo.find_nearest(v.co)
        if h[0] is None: continue
        nb = h[1] if h[1].dot(v.co - h[0]) >= 0 else -h[1]
        dist = (v.co - h[0]).dot(nb); lim = OFF[i] + 0.0012 - folga
        if dist > lim: v.co = h[0] + nb * lim; n += 1
    return n


def bainha_gola(bm, laco, comp, esp, tag):
    """Dobra da borda da gola para dentro (espessura), na direção contínua 'longe do eixo do pescoço' (sem espinhos no V)."""
    lay = bm.faces.layers.int.get('peca'); bm.normal_update(); n = len(laco)
    novos = []
    for v in laco:
        nn = Vector()
        for f in v.link_faces: nn += f.normal
        nn.normalize()
        if nn.dot(Vector((v.co.x, v.co.y - 0.03, 0))) < 0: nn = -nn
        r = v.co - Vector((0, C_PESCOCO.y, v.co.z + 0.05)); d = (r - nn * r.dot(nn)).normalized()
        novos.append(bm.verts.new(v.co + d * comp - nn * esp))
    for _ in range(3):                                      # fileira de dentro lisa
        cs = [x.co.copy() for x in novos]
        for i in range(1, n - 1): novos[i].co = (cs[i - 1] + cs[i] * 2 + cs[i + 1]) / 4
    for i in range(n):
        j = (i + 1) % n
        try: f = bm.faces.new((laco[j], laco[i], novos[i], novos[j])); f[lay] = tag
        except ValueError: pass
    for i in range(n):
        e = bm.edges.get((laco[i], laco[(i + 1) % n]))
        if e: e.smooth = False


def assentar_em_ordem(laco, pts):
    """Borda do tecido na curva EM ORDEM (30/10): começa na ponta do V, cada vértice vai para a mesma fração do comprimento
    (o 'ponto mais perto' trocava vizinhos no encontro do V com o anel e fazia um dente)."""
    i0 = min(range(len(laco)), key=lambda i: laco[i].co.z)
    L = laco[i0:] + laco[:i0]
    if (L[1].co.x > 0) != (pts[1].x > 0): L = [L[0]] + L[1:][::-1]
    def acum(P):
        c = [0.0]
        for a, b in zip(P, P[1:] + P[:1]): c.append(c[-1] + (b - a).length)
        return c
    cl = acum([v.co.copy() for v in L]); cp = acum(pts)
    k = 0; Pc = pts + pts[:1]
    for v, s in zip(L, cl[:-1]):
        alvo = s / cl[-1] * cp[-1]
        while k < len(cp) - 2 and cp[k + 1] < alvo: k += 1
        t = (alvo - cp[k]) / max(1e-9, cp[k + 1] - cp[k]); v.co = Pc[k].lerp(Pc[k + 1], t)
