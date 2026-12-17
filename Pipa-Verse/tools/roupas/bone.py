# 29/10/2026 — boné de 6 gomos (gari e policial) pela guia HAT do Genies: a copa cobre TODA a parte do crânio da guia com
# folga (o cabelo é achatado pelo blendshape "hair_geo_blendShape" = modoCabeloChapeu 1), não desce além da borda dela e
# a aba fica por cima do plano da aba da guia (inclinado 15°). Malha em grade (gomo x altura), quads, sem furos.
import bpy, bmesh, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

C = Vector((0.0, 0.039, 1.400))     # centro do crânio da guia


def cranio_bvh():
    """Só a ilha do crânio da guia HAT (a outra ilha é o disco da aba)."""
    o = bpy.data.objects['HAT_guide']
    bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
    aba = [f for f in bm.faces if max(abs(v.co.x) for v in f.verts) > 0.13 or min(v.co.y for v in f.verts) < -0.12]
    # a ilha do disco é a que chega longe; tira por conectividade
    vis = set(); ilhas = []
    for f in bm.faces:
        if f in vis: continue
        st = [f]; comp = []; vis.add(f)
        while st:
            g = st.pop(); comp.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h not in vis: vis.add(h); st.append(h)
        ilhas.append(comp)
    disco = max(ilhas, key=lambda c: max(abs(v.co.x) for f in c for v in f.verts))
    bmesh.ops.delete(bm, geom=list(disco), context='FACES')
    t = BVHTree.FromBMesh(bm); bm.free(); return t


def direcao(th, ph):
    """th: 0 = frente (−Y), cresce para a esquerda do boneco (+X); ph: elevação."""
    return Vector((np.sin(th) * np.cos(ph), -np.cos(th) * np.cos(ph), np.sin(ph)))


def copa(bm, P, cr):
    nu, nv = P['gomos'] * P['div_gomo'], P['fileiras']
    # elevação da borda em cada ângulo = onde a guia do crânio começa
    base = []
    for i in range(nu):
        th = 2 * np.pi * i / nu
        for ph in np.radians(np.arange(-40, 60, 0.5)):
            h = cr.ray_cast(C + direcao(th, ph) * 0.4, -direcao(th, ph), 0.5)
            if h[0] is not None: base.append(ph + np.radians(0.3)); break
        else: base.append(np.nan)
    base = np.array(base)
    # colunas em que o raio não achou a guia (orelha): interpola entre as vizinhas, em volta do círculo
    ok = ~np.isnan(base); idx = np.arange(nu)
    base = np.interp(idx, np.r_[idx[ok] - nu, idx[ok], idx[ok] + nu], np.r_[base[ok], base[ok], base[ok]])
    # mediana de 5 tira degrau isolado
    base = np.array([np.median(np.take(base, range(i - 2, i + 3), mode='wrap')) for i in range(nu)])
    for _ in range(6): base = (np.roll(base, 1) + base * 2 + np.roll(base, -1)) / 4   # borda lisa (sem dente)
    vs = []; rguia = {}
    for i in range(nu):
        th = 2 * np.pi * i / nu; col = []
        for j in range(nv):
            t = j / (nv - 1); ph = base[i] + (np.radians(88) - base[i]) * (1 - (1 - t) ** 1.25)
            d = direcao(th, ph)
            h = cr.ray_cast(C + d * 0.4, -d, 0.5)
            p = h[0] if h[0] is not None else C + d * 0.11
            rguia[(i, j)] = (p - C).length
            # folga sobre a guia (mais na frente: gomos da frente são estruturados e ficam em pé)
            fr = max(0.0, np.cos(th)); sobe = (1 - np.cos(np.pi * min(t / 0.35, 1.0))) / 2
            folga = P['folga'] + P['folga_frente'] * fr * sobe * (1 - t ** 3)
            col.append(bm.verts.new(p + d * folga))
        vs.append(col)
    # alisa o raio de cada coluna (a guia tem degraus): 4 passadas 1D, sem mexer na borda
    # copa lisa nas duas direções (a guia tem degraus e buracos atrás da orelha): Laplaciano na grade inteira — a borda
    # só alisa em volta — e depois cada ponto fica, no mínimo, 2,5 mm fora da guia NA DIREÇÃO do centro do crânio
    for it in range(30):
        novo = {}
        for i in range(nu):
            for j in range(nv - 1):
                p = vs[i][j].co; a, b = vs[(i - 1) % nu][j].co, vs[(i + 1) % nu][j].co
                if j == 0: q = p * 0.5 + (a + b) * 0.25
                else: q = p * 0.4 + (a + b + vs[i][j - 1].co + vs[i][j + 1].co) * 0.15
                novo[(i, j)] = q
        for (i, j), q in novo.items(): vs[i][j].co = q
        if it % 5 == 4 or it == 29:
            for i in range(nu):
                for j in range(nv - 1):
                    d = (vs[i][j].co - C).normalized(); h = cr.ray_cast(C + d * 0.4, -d, 0.5)
                    if h[0] is not None:
                        rmin = (h[0] - C).length + P['folga']
                        if (vs[i][j].co - C).length < rmin: vs[i][j].co = C + d * rmin
    # costuras dos gomos (como na foto): vinco de 0,9 mm nas 6 emendas, sumindo perto do botão e da borda
    if P.get('vinco', 0.0009):
        for i in range(0, nu, P['div_gomo']):
            for j in range(1, nv - 1):
                t = j / (nv - 1); w = min(1.0, t / 0.15) * min(1.0, (1 - t) / 0.12)
                d = (vs[i][j].co - C).normalized(); vs[i][j].co -= d * P.get('vinco', 0.0009) * w
    for i in range(nu):
        i2 = (i + 1) % nu
        for j in range(nv - 1):
            bm.faces.new((vs[i][j], vs[i2][j], vs[i2][j + 1], vs[i][j + 1]))   # normal para fora
    topo = bm.verts.new(sum((vs[i][-1].co for i in range(nu)), Vector()) / nu + Vector((0, 0, 0.002)))
    for i in range(nu): bm.faces.new((vs[i][-1], vs[(i + 1) % nu][-1], topo))
    return vs, topo


def dobra_copa(bm, vs, comp=0.012, esp=0.002):
    """Barra virada para dentro da copa: sobe pela parede do gomo e fica 2 mm para dentro (nunca para fora)."""
    nu = len(vs); novos = []
    for i in range(nu):
        b, c = vs[i][0].co, vs[i][1].co
        sobe = (c - b).normalized()
        if sobe.z < 0.3: sobe = Vector((0, 0, 1))          # a fileira de cima nunca serve de guia se estiver mais baixa
        dentro = Vector((C.x - b.x, C.y - b.y, 0)).normalized()
        novos.append(bm.verts.new(b + sobe * comp + dentro * esp))
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    for i in range(nu):
        j = (i + 1) % nu
        f = bm.faces.new((vs[j][0], vs[i][0], novos[i], novos[j])); f[lay] = 10
        e = bm.edges.get((vs[i][0], vs[j][0]))
        if e: e.smooth = False
    return novos


def aba(bm, P, vs):
    """Aba curva na frente: sai da borda da copa, comprimento P['aba'], cai 12° e curva nos lados; 4 mm de espessura."""
    nu = len(vs); meia = P['abre_aba']
    idx = [i for i in range(nu) if np.cos(2 * np.pi * i / nu) > np.cos(meia) - 1e-6]
    idx.sort(key=lambda i: ((2 * np.pi * i / nu + np.pi) % (2 * np.pi)) - np.pi)
    nl = 6; cima, baixo = [], []
    for i in idx:
        th = ((2 * np.pi * i / nu + np.pi) % (2 * np.pi)) - np.pi
        b = vs[i][0].co.copy()
        hor = (Vector((np.sin(th), -np.cos(th), 0)) * 0.45 + Vector((0, -1, 0)) * 0.55).normalized()   # aba aponta para a frente
        L = P['aba'] * max(0.0, 1 - (th / meia) ** 2) ** 0.75 + 0.0015
        lc, lb = [], []
        for k in range(nl):
            s = k / (nl - 1)
            # cai 12° e curva (os lados descem mais: aba arredondada)
            q = b + hor * L * s - Vector((0, 0, 1)) * (np.tan(np.radians(P['cai_aba'])) * L * s + P['curva_aba'] * (th / meia) ** 2 * s)
            esp = P['esp_aba'] * min(1.0, (1 - abs(th) / meia) * 6 + 0.15)
            lc.append(bm.verts.new(q)); lb.append(bm.verts.new(q - Vector((0, 0, esp))))
        cima.append(lc); baixo.append(lb)
    m = len(idx)
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    antes = set(bm.faces)
    for a in range(m - 1):
        for k in range(nl - 1):
            bm.faces.new((cima[a][k], cima[a + 1][k], cima[a + 1][k + 1], cima[a][k + 1]))
            bm.faces.new((baixo[a][k], baixo[a][k + 1], baixo[a + 1][k + 1], baixo[a + 1][k]))
        bm.faces.new((cima[a][-1], cima[a + 1][-1], baixo[a + 1][-1], baixo[a][-1]))   # borda da frente
        for e_ in (bm.edges.get((cima[a][-1], cima[a + 1][-1])), bm.edges.get((baixo[a][-1], baixo[a + 1][-1]))):
            if e_: e_.smooth = False                        # quina da aba (referência dos pespontos)
    for a in (0, m - 1):                                                                 # pontas
        for k in range(nl - 1):
            try: bm.faces.new((cima[a][k], cima[a][k + 1], baixo[a][k + 1], baixo[a][k]))
            except ValueError: pass
    for a in range(m - 1):                                                               # costura com a copa (por baixo)
        try: bm.faces.new((baixo[a][0], baixo[a + 1][0], cima[a + 1][0], cima[a][0]))
        except ValueError: pass
    for f in bm.faces:
        if f not in antes: f[lay] = 13                   # aba (pesponto em fileiras)
    return cima, baixo


def botao_topo(bm, topo, r=0.009, alto=0.006, seg=16):
    n = Vector((0, 0, 1)); t = Vector((1, 0, 0)); b = Vector((0, 1, 0))
    aneis = [(r * 0.6, -0.0005), (r, alto * 0.35), (r * 0.85, alto * 0.8), (r * 0.4, alto)]
    vs = [[bm.verts.new(topo.co + n * z + (t * np.cos(2 * np.pi * k / seg) + b * np.sin(2 * np.pi * k / seg)) * rr) for k in range(seg)] for rr, z in aneis]
    for a, c in zip(vs[:-1], vs[1:]):
        for k in range(seg): bm.faces.new((a[k], a[(k + 1) % seg], c[(k + 1) % seg], c[k]))
    tp = bm.verts.new(topo.co + n * alto * 1.05)
    for k in range(seg): bm.faces.new((vs[-1][k], vs[-1][(k + 1) % seg], tp))


GARI = dict(gomos=6, div_gomo=8, fileiras=16, folga=0.004, folga_frente=0.010, aba=0.072, abre_aba=np.radians(64),
            cai_aba=14, curva_aba=0.016, esp_aba=0.004)
POLICIAL = dict(GARI)
