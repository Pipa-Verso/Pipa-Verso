# 30/10/2026 — veste o Digo (Avatar/Digo_Genies.blend) com as roupas dele (Roupas/Digo/Roupas_Digo.blend, versões _M):
# a peça masculina recebe exatamente o que o jogo faz no corpo (corpo_jogo.montar: preset Heavy + campo do Digo pelos
# pesos da peça), então o que se vê aqui é o que o Unity vai mostrar.
import bpy, sys, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas"); sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import importar_pecas as ip, unity_mesh as um, corpo_jogo as CJ
ARQ = r"D:/Pipa Verse/Pipa-Verse/Roupas/Digo/Roupas_Digo.blend"
PECAS = ['Camiseta_Digo_M', 'Bermuda_Digo_M', 'Tenis_Digo_M', 'Meia_Digo_M']


def trazer():
    col = bpy.data.collections.get('Digo_roupas') or bpy.data.collections.new('Digo_roupas')
    if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
    for n in PECAS:
        o = bpy.data.objects.get(n)
        if o: bpy.data.objects.remove(o)
    with bpy.data.libraries.load(ARQ) as (a, b): b.objects = list(PECAS)
    for o in b.objects:
        col.objects.link(o); mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
        for m in list(o.modifiers): o.modifiers.remove(m)
    bpy.data.orphans_purge(do_recursive=True)   # materiais/imagens das peças trazidas antes
    return [bpy.data.objects[n] for n in PECAS]


def parte(o, W):
    """Peça do Blender -> malha no formato do unity_mesh (pos Unity, 4 pesos, bindposes do esqueleto)."""
    me = o.data; nv = len(me.vertices)
    P = np.array([o.matrix_world @ v.co for v in me.vertices])
    gn = [g.name for g in o.vertex_groups]; ossos = [n for n in gn if n in W]; ix = {n: i for i, n in enumerate(ossos)}
    Wt = np.zeros((nv, len(ossos)))
    for v in me.vertices:
        for g in v.groups:
            n = gn[g.group]
            if n in ix: Wt[v.index, ix[n]] = g.weight
    idx = np.argsort(-Wt, 1)[:, :4]; w = np.take_along_axis(Wt, idx, 1); w /= np.maximum(w.sum(1, keepdims=True), 1e-9)
    if idx.shape[1] < 4:                     # peça de um osso só (boné): completa com peso zero
        falta = 4 - idx.shape[1]; idx = np.hstack([idx, np.zeros((nv, falta), int)]); w = np.hstack([w, np.zeros((nv, falta))])
    return dict(pos=CJ.b2u(P), peso=w, osso=idx.astype(float), bindposes=[np.linalg.inv(W[n]) for n in ossos]), ossos


def deformar(objs):
    pc = ip.ler_peca(ip.PECAS_DIR + "/AvatarBase_recmdZ4c4ENEO817.asset", True)
    corpo = [(um.ler_malha(p['malha']), p['ossos']) for p in pc if p['malha']]
    _esq, W = CJ.ligacao(corpo)
    rel = {}
    for o in objs:
        m, ossos = parte(o, W)
        base = CJ.montar(corpo + [(m, ossos)], 'Male', '-', None)[-1]   # sem preset nem forma: tem que voltar igual
        V = CJ.montar(corpo + [(m, ossos)], 'Male', 'Heavy', 'digo')[-1]
        P0 = np.array([v.co[:] for v in o.data.vertices])
        o.shape_key_clear(); o.shape_key_add(name='Base')
        k = o.shape_key_add(name='Digo', from_mix=False); k.data.foreach_set('co', np.asarray(V, dtype=np.float64).ravel()); k.value = 1.0
        rel[o.name] = dict(confere_mm=round(float(np.abs(base - P0).max()) * 1000, 2), desloc_max_mm=round(float(np.linalg.norm(V - P0, axis=1).max()) * 1000, 1))
    return rel


def folga_pescoco(o, folga=0.003, raio=0.030, plato=0.008, passos=4):
    """A cabeça do Digo (Meshy) desce num tubo mais grosso que o pescoço Genies e atravessava a gola. Para cada ponto da
    camiseta acima da boca do tubo: raio horizontal para fora do eixo do pescoço; número ímpar de batidas na cabeça =
    dentro do tubo (falta = distância até a parede + folga); fora mas a menos de 'folga' da parede = falta o resto.
    A correção vai para fora na horizontal e espalha com queda suave em 'raio'. Grava na malha base da peça (vai para o
    jogo) e refaz a deformação. Devolve o pior caso antes/depois (mm)."""
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    from mathutils.kdtree import KDTree
    cab = bpy.data.objects['Digo_cabeca']
    dg = bpy.context.evaluated_depsgraph_get(); ce = cab.evaluated_get(dg); me = ce.to_mesh(); me.calc_loop_triangles()
    T = np.array([cab.matrix_world @ v.co for v in me.vertices])
    bvh = BVHTree.FromPolygons([Vector(p) for p in T], [tuple(t.vertices) for t in me.loop_triangles]); ce.to_mesh_clear()
    z0 = T[:, 2].min() + 0.002
    anel = T[(T[:, 2] < z0 + 0.02)]; cx, cy = (anel[:, 0].min() + anel[:, 0].max()) / 2, (anel[:, 1].min() + anel[:, 1].max()) / 2
    def medir(C):
        falta = np.zeros(len(C)); dirs = np.zeros_like(C)
        for i, p in enumerate(C):
            if p[2] < z0 or p[2] > 1.26: continue
            d = Vector((p[0] - cx, p[1] - cy, 0.0))
            if d.length < 1e-6: continue
            d.normalize(); dirs[i] = d[:]
            o_ = Vector(p); hits = []; q = o_.copy()
            for _ in range(8):
                loc, nor, idx, dist = bvh.ray_cast(q, d)
                if loc is None: break
                hits.append((loc - o_).length); q = loc + d * 1e-5
            if len(hits) % 2 == 1: falta[i] = hits[0] + folga
            else:
                loc, nor, idx, dist = bvh.find_nearest(o_)
                if loc is not None and dist < folga: falta[i] = folga - dist
        return falta, dirs
    kb = o.data.shape_keys.key_blocks; C = np.array([v.co[:] for v in kb['Digo'].data]); P = np.array([v.co[:] for v in kb['Base'].data]); P0 = P.copy()
    falta, _ = medir(C); antes = float(falta.max()); n_antes = int((falta > folga).sum())
    kd = KDTree(len(C))
    for i, p in enumerate(C): kd.insert(Vector(p), i)
    kd.balance()
    for _ in range(passos):
        falta, dirs = medir(C); idx = np.where(falta > 1e-4)[0]
        if not len(idx): break
        D = np.zeros_like(C); peso = np.zeros(len(C))
        for i in idx:
            for (_co, j, dist) in kd.find_range(Vector(C[i]), raio):
                t = min(1.0, max(0.0, (dist - plato) / (raio - plato))); w = 1 - t * t * (3 - 2 * t)   # patamar: as 2 camadas da gola andam juntas
                if w * falta[i] > peso[j]: D[j] = (dirs[j] if dirs[j].any() else dirs[i]) * falta[i] * w; peso[j] = w * falta[i]
        P = P + D; C = C + D
    mexidos = int((np.linalg.norm(P - P0, axis=1) > 1e-5).sum())
    np.save(r"D:/Pipa Verse/Pipa-Verse/Roupas/Digo/" + o.name + "_gola.npy", P - P0)   # mesma correção vai para o arquivo das roupas
    kb['Base'].data.foreach_set('co', P.ravel()); o.data.vertices.foreach_set('co', P.ravel())
    deformar([o])
    C = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data]); falta, _ = medir(C)
    return dict(eixo=(round(cx, 3), round(cy, 3)), antes_mm=round(antes * 1000, 1), dentro_antes=n_antes, depois_mm=round(float(falta.max()) * 1000, 1),
                dentro_depois=int((falta > folga).sum()), mexidos=mexidos, maior_desloc_mm=round(float(np.linalg.norm(P - P0, axis=1).max()) * 1000, 1))


def esconder_pele():
    """Como o jogo (exportar_unity.esconder): na pose de ligação, triângulo da pele coberto pelo tecido de qualquer peça
    sai. Aqui vira um grupo 'coberto' (vértices com todas as faces cobertas) + modificador Máscara, só para conferir."""
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
    import exportar_unity as EU
    vs, ts = [], []
    for n in PECAS:
        o = bpy.data.objects[n]; kb = o.data.shape_keys.key_blocks['Base']; o.data.calc_loop_triangles(); b = len(vs)
        vs += [Vector(x.co) for x in kb.data]; ts += [tuple(b + i for i in t.vertices) for t in o.data.loop_triangles]
    bvh = BVHTree.FromPolygons(vs, ts)
    tn = []
    for t in ts:
        a, b_, c = vs[t[0]], vs[t[1]], vs[t[2]]; n = (b_ - a).cross(c - a); tn.append(n.normalized() if n.length > 1e-12 else n)
    out = {}
    for nome in ('Digo_genies_6_pele',):
        ob = bpy.data.objects[nome]; me = ob.data; V = [Vector(x.co) for x in me.shape_keys.key_blocks['Base'].data]
        cob = np.zeros(len(me.polygons), bool)
        for p in me.polygons:
            pts = [V[i] for i in p.vertices]; a, b_, c = pts[0], pts[1], pts[2]; n = (b_ - a).cross(c - a)
            if n.length < 1e-12: continue
            n.normalize(); q = pts + [sum(pts, Vector()) / len(pts)]
            cob[p.index] = all(EU._coberto(bvh, tn, x, n) for x in q)
        livre = np.zeros(len(me.vertices), bool)
        for p in me.polygons:
            if not cob[p.index]: livre[list(p.vertices)] = True
        g = ob.vertex_groups.get('coberto') or ob.vertex_groups.new(name='coberto')
        g.remove(list(range(len(me.vertices)))); g.add([int(i) for i in np.where(~livre)[0]], 1.0, 'REPLACE')
        m = ob.modifiers.get('esconder') or ob.modifiers.new('esconder', 'MASK')
        m.vertex_group = 'coberto'; m.invert_vertex_group = True
        out[nome] = (int(cob.sum()), len(me.polygons))
    return out


def _faixas(Q, eixo_c, eixo_d, alvo_r, t_bins, ang_bins=24, so_encolher=True):
    """Escala radial por faixa (t ao longo do eixo x ângulo) em volta de um eixo: o raio de fora (p90) de cada faixa vai
    para alvo_r(t, ang). As camadas (bainha por dentro) escalam juntas. Devolve o deslocamento de cada ponto."""
    d = eixo_d / np.linalg.norm(eixo_d); R = Q - eixo_c; t = R @ d
    rad = R - np.outer(t, d); r = np.linalg.norm(rad, axis=1)
    u = np.cross(d, [0, 0, 1.0]) if abs(d[2]) < 0.9 else np.array([1.0, 0, 0]); u /= np.linalg.norm(u); w = np.cross(d, u)
    ang = np.arctan2(rad @ w, rad @ u)
    ia = ((ang + np.pi) / (2 * np.pi) * ang_bins).astype(int) % ang_bins
    it = np.clip(np.digitize(t, t_bins) - 1, 0, len(t_bins) - 2)
    E = np.ones((len(t_bins) - 1, ang_bins))
    for i in range(len(t_bins) - 1):
        for j in range(ang_bins):
            m = (it == i) & (ia == j)
            if m.sum() < 3: continue
            tm = (t_bins[i] + t_bins[i + 1]) / 2; aj = -np.pi + (j + 0.5) * 2 * np.pi / ang_bins
            e = alvo_r(tm, aj) / max(np.percentile(r[m], 90), 1e-6)
            E[i, j] = min(1.0, e) if so_encolher else e
    for _ in range(3):   # suaviza (ângulo circular, t com borda)
        E = (np.roll(E, 1, 1) + 2 * E + np.roll(E, -1, 1)) / 4
        E = np.vstack([E[:1], E, E[-1:]]); E = (E[:-2] + 2 * E[1:-1] + E[2:]) / 4
    s = E[it, ia]
    return rad * (s - 1)[:, None], t, r


def ajustar_camiseta(o, folga_manga=0.012, folga_quadril=0.018, passos=10):
    """Manga e barra no corpo do Digo (30/10, pedido do Eduardo): manga sem boca de sino (raio = braço + folga, reta até a
    barra) e camiseta caindo reta da barriga para baixo (sem saia na barra), sem encostar no corpo. Feito no Digo e
    levado para a malha base (vai para o jogo)."""
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    pele = bpy.data.objects['Digo_genies_6_pele']; me = pele.data; me.calc_loop_triangles()
    S = np.array([v.co[:] for v in me.shape_keys.key_blocks['Digo'].data])
    bvh = BVHTree.FromPolygons([Vector(p) for p in S], [tuple(t.vertices) for t in me.loop_triangles])
    def r_pele(c, dvec, t, ang, ultima=False):
        """raio da pele em volta do eixo, no ponto t/ângulo (raio do eixo para fora, batida mais longe)."""
        dd = dvec / np.linalg.norm(dvec); u = np.cross(dd, [0, 0, 1.0]) if abs(dd[2]) < 0.9 else np.array([1.0, 0, 0]); u /= np.linalg.norm(u); w = np.cross(dd, u)
        p = c + dd * t; dirr = u * np.cos(ang) + w * np.sin(ang)
        # de dentro (eixo) para fora: 1ª batida = pele do membro; no tronco/quadril a última (entre as pernas a 1ª é a coxa de dentro)
        q = Vector(p); melhor = 0.0
        for _ in range(6):
            loc = bvh.ray_cast(q, Vector(dirr), 0.30)[0]
            if loc is None: break
            melhor = float(np.dot(np.array(loc) - p, dirr))
            if not ultima: break
            q = loc + Vector(dirr) * 1e-4
        return melhor
    kb = o.data.shape_keys.key_blocks; C0 = np.array([v.co[:] for v in kb['Digo'].data]); C = C0.copy()
    D = np.zeros_like(C)
    # distância pela malha até a barra da manga (peça 11): a correção da manga vale 100 % na barra e some até 'L_manga'
    import heapq
    vals = np.array([x.value for x in o.data.attributes['peca'].data])
    viz = [[] for _ in range(len(C))]
    for e in o.data.edges:
        a_, b_ = e.vertices; l_ = float(np.linalg.norm(C[a_] - C[b_])); viz[a_].append((b_, l_)); viz[b_].append((a_, l_))
    g = np.full(len(C), 9.0); h = []
    for p in o.data.polygons:
        if vals[p.index] == 11:
            for i in p.vertices: g[i] = 0.0
    h = [(0.0, i) for i in np.where(g == 0)[0]]; heapq.heapify(h)
    while h:
        d0, i = heapq.heappop(h)
        if d0 > g[i] or d0 > 0.2: continue
        for j, l_ in viz[i]:
            if d0 + l_ < g[j]: g[j] = d0 + l_; heapq.heappush(h, (g[j], j))
    L_manga = 0.11
    w_manga = np.clip(1 - g / L_manga, 0, 1); w_manga = w_manga * w_manga * (3 - 2 * w_manga)
    # --- mangas: eixo do braço pelos ossos de torção (ombro -> cotovelo); manga = passou da lateral do tronco e perto do braço
    esq = bpy.data.objects['Esq_Digo_genies']; rel = {}
    for lado, nome in ((1, 'Left'), (-1, 'Right')):
        b0 = esq.data.bones[nome + 'ArmTwist1Bind']; b1 = esq.data.bones[nome + 'ForeArmTwist1Bind']
        c = np.array(esq.matrix_world @ b0.head_local); dvec = np.array(esq.matrix_world @ b1.head_local) - c
        dn = dvec / np.linalg.norm(dvec)
        tq_all = (C - c) @ dn; rq_all = np.linalg.norm((C - c) - np.outer(tq_all, dn), axis=1)
        m = (C[:, 0] * lado > 0) & (w_manga > 0)
        Q = C[m]; tq = tq_all[m]; t1 = float(tq.max()); cav = 0.06
        def alvo(t, a_, c=c, dvec=dvec):
            rp = r_pele(c, dvec, t, a_); return rp + folga_manga if rp > 0 else 1e9
        dQ, tt, rr = _faixas(Q, c, dvec, alvo, np.linspace(float(tq.min()) - 0.002, t1 + 0.002, 10))
        fade = w_manga[m]
        D[m] += dQ * fade[:, None]
        boca = tq > t1 - 0.012
        rel['manga_' + nome] = dict(boca_antes_mm=round(float(np.percentile(rr[boca], 90)) * 1000, 1), braco_mm=round(r_pele(c, dvec, t1 - 0.01, 0.0) * 1000, 1),
                                   mexida_max_mm=round(float(np.linalg.norm(dQ * fade[:, None], axis=1).max()) * 1000, 1))
    # --- barra: abaixo da barriga a camiseta cai reta (sem abrir) e fica a folga_quadril do corpo
    tronco = C[:, 2] < 0.85        # barra: só pela altura (as mangas ficam acima de 0,93)
    ctr = np.array([0.0, float(np.median(S[(np.abs(S[:, 0]) < 0.15) & (S[:, 2] > 0.8) & (S[:, 2] < 0.95), 1])), 0.0])
    zb = C[tronco, 2].min(); zbar = 0.95
    Q = C[tronco]
    R = Q[:, :2] - ctr[:2]; r = np.hypot(R[:, 0], R[:, 1]); ang = np.arctan2(R[:, 1], R[:, 0])
    NA = 24; ia = ((ang + np.pi) / (2 * np.pi) * NA).astype(int) % NA
    cap = np.zeros(NA)
    for j in range(NA):
        m = (ia == j) & (Q[:, 2] > 0.78) & (Q[:, 2] < zbar)
        cap[j] = np.percentile(r[m], 95) if m.sum() > 3 else 1e9
    cap = (np.roll(cap, 1) + 2 * cap + np.roll(cap, -1)) / 4
    def alvo_b(t, a):
        j = int((a + np.pi) / (2 * np.pi) * NA) % NA
        rp = r_pele(np.array([ctr[0], ctr[1], 0.0]), np.array([0, 0, 1.0]), t, a, ultima=True)
        return cap[j] if rp <= 0 else min(cap[j], rp + folga_quadril) if rp + folga_quadril < cap[j] else cap[j]
    bins = np.linspace(zb - 0.002, 0.80, 10)
    dQ, tt, _ = _faixas(Q, np.array([ctr[0], ctr[1], 0.0]), np.array([0, 0, 1.0]), alvo_b, bins)
    fade = np.clip((0.80 - tt) / 0.05, 0, 1)
    D[tronco] += dQ * fade[:, None]
    rel['barra_mexida_max_mm'] = round(float(np.linalg.norm(dQ * fade[:, None], axis=1).max()) * 1000, 1)
    C = C0 + D
    # --- nada encosta: pele e bermuda (cós/cordão) a menos de 3 mm empurram para fora (pela normal da superfície)
    bm_ = bpy.data.objects['Bermuda_Digo_M']; mb = bm_.data; mb.calc_loop_triangles()
    Bv = np.array([v.co[:] for v in mb.shape_keys.key_blocks['Digo'].data])
    bvh_b = BVHTree.FromPolygons([Vector(p) for p in Bv], [tuple(t.vertices) for t in mb.loop_triangles])
    for alvo_bvh, perto in ((bvh, 0.03), (bvh_b, 0.02)):
        for i, p in enumerate(C):
            if alvo_bvh is bvh_b and p[2] > 0.80: continue
            loc, nor, _, dist = alvo_bvh.find_nearest(Vector(p))
            if loc is None or dist > perto: continue
            if alvo_bvh is bvh_b:                         # bermuda é casca: o lado de fora é o que aponta para longe do eixo
                fora = Vector((loc.x, loc.y - 0.03, 0.0)); nor = nor if nor.dot(fora) >= 0 else -nor
            s_ = (Vector(p) - loc).dot(nor)
            if s_ < 0.003: C[i] = np.array(loc + nor * 0.003)
    # --- leva para a malha base: base += (alvo - resultado), 'passos' vezes
    P = np.array([v.co[:] for v in kb['Base'].data]); alvoC = C.copy()
    for _ in range(passos):
        atual = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])
        if np.abs(alvoC - atual).max() < 0.0003: break
        P = P + 0.75 * (alvoC - atual)       # o braço do Digo engorda (preset + campo): passo amortecido para convergir
        o.data.shape_keys.key_blocks['Base'].data.foreach_set('co', P.ravel()); o.data.vertices.foreach_set('co', P.ravel())
        deformar([o])
    fin = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])
    rel['erro_mm'] = round(float(np.abs(fin - alvoC).max()) * 1000, 2); rel['maior_mexida_mm'] = round(float(np.linalg.norm(D, axis=1).max()) * 1000, 1)
    return rel


def simular_camiseta(o, quadros=60, preso_z=1.09, encolhe_manga=0.30, L_manga=0.11):
    """Pano de verdade no corpo do Digo (30/10): a camiseta (já na forma do Digo) cai com gravidade sobre a pele, o
    pescoço e a bermuda (colisão), presa só na gola e no alto dos ombros. Manga assenta no braço e a barra cai reta da
    barriga. O resultado vira o alvo 'Digo' e é levado para a malha base (vai para o jogo). Devolve medidas."""
    from mathutils import Vector
    kb = o.data.shape_keys.key_blocks; C0 = np.array([v.co[:] for v in kb['Digo'].data]); P0 = np.array([v.co[:] for v in kb['Base'].data])
    import bmesh
    from mathutils.kdtree import KDTree
    for n in ('tmp_sim_camiseta', 'tmp_colisao_bermuda'):
        x = bpy.data.objects.get(n)
        if x: bpy.data.objects.remove(x)
    # cópia soldada: barras, gola e corpo da camiseta são peças só encostadas; soltas, a barra caía como uma tira
    bm = bmesh.new(); bm.from_mesh(o.data)
    for v, p in zip(bm.verts, C0): v.co = Vector(p)
    lay = bm.faces.layers.int.get('peca')
    gola = {v.index for f in bm.faces if f[lay] == 9 for v in f.verts}
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0006)
    # peças soltas (barras das mangas etc.) saem da simulação e depois seguem o pano vizinho
    bm.verts.ensure_lookup_table(); comp = {}; cid = 0
    for v0 in bm.verts:
        if v0.index in comp: continue
        pilha = [v0]; comp[v0.index] = cid
        while pilha:
            v = pilha.pop()
            for e in v.link_edges:
                w_ = e.other_vert(v)
                if w_.index not in comp: comp[w_.index] = cid; pilha.append(w_)
        cid += 1
    cont = np.bincount(list(comp.values())); principal = int(cont.argmax())
    soltos = [v for v in bm.verts if comp[v.index] != principal]
    print('pecas soltas', cid - 1, 'vertices', len(soltos))
    bmesh.ops.delete(bm, geom=soltos, context='VERTS')
    me = bpy.data.meshes.new('tmp_sim_camiseta'); bm.to_mesh(me); bm.free()
    W = np.array([v.co[:] for v in me.vertices]); W0 = W.copy()
    kd = KDTree(len(W))
    for i, p in enumerate(W): kd.insert(Vector(p), i)
    kd.balance()
    achado = [kd.find(Vector(p)) for p in C0]
    mapa = np.array([a_[1] for a_ in achado]); solto = np.array([a_[2] > 0.0008 for a_ in achado])
    viz4 = None   # vizinhos das peças soltas: escolhidos depois, só entre os pontos da boca da manga
    sim = bpy.data.objects.new('tmp_sim_camiseta', me); bpy.data.collections['Digo_roupas'].objects.link(sim)
    g = sim.vertex_groups.new(name='preso')
    golaW = {int(mapa[i]) for i in gola}
    for i, p in enumerate(W):
        w = 1.0 if (i in golaW or p[2] > preso_z + 0.03) else max(0.0, (p[2] - preso_z) / 0.03) if p[2] > preso_z and abs(p[0]) < 0.17 else 0.0
        if w > 0: g.add([i], w, 'REPLACE')
    # bermuda para colisão sem o cordão (fino, atravessava o pano)
    bo = bpy.data.objects['Bermuda_Digo_M']; bb = bmesh.new(); bb.from_mesh(bo.data)
    Bv = np.array([v.co[:] for v in bo.data.shape_keys.key_blocks['Digo'].data])
    for v, p in zip(bb.verts, Bv): v.co = Vector(p)
    lb = bb.faces.layers.int.get('peca'); bmesh.ops.delete(bb, geom=[f for f in bb.faces if f[lb] in (7, 8)], context='FACES')
    mb = bpy.data.meshes.new('tmp_colisao_bermuda'); bb.to_mesh(mb); bb.free()
    colb = bpy.data.objects.new('tmp_colisao_bermuda', mb); bpy.data.collections['Digo_roupas'].objects.link(colb); colb.hide_render = True
    # manga: o pano encolhe (0 % na axila -> encolhe_manga na barra) e fecha sobre o braço; distância pela malha até a boca
    import heapq
    bmW = bmesh.new(); bmW.from_mesh(me); bmW.verts.ensure_lookup_table()
    gd = np.full(len(W), 9.0)
    for v in bmW.verts:
        if v.is_boundary and abs(v.co.x) > 0.22 and 0.92 < v.co.z < 1.10: gd[v.index] = 0.0   # boca da manga (a barra da camiseta fica abaixo de 0,7)
    hq = [(0.0, int(i)) for i in np.where(gd == 0)[0]]; heapq.heapify(hq)
    while hq:
        d0, i = heapq.heappop(hq)
        if d0 > gd[i] or d0 > L_manga: continue
        for e in bmW.verts[i].link_edges:
            j = e.other_vert(bmW.verts[i]).index; l_ = e.calc_length()
            if d0 + l_ < gd[j]: gd[j] = d0 + l_; heapq.heappush(hq, (gd[j], j))
    bmW.free()
    # forma de repouso: só a manga mais fechada em volta do eixo do braço (pelos ossos de torção); o pano puxa para ela
    esq = bpy.data.objects['Esq_Digo_genies']; Wr = W.copy(); wq = np.zeros(len(W))
    for lado, nome in ((1, 'Left'), (-1, 'Right')):
        c = np.array(esq.matrix_world @ esq.data.bones[nome + 'ArmTwist1Bind'].head_local)
        dn = np.array(esq.matrix_world @ esq.data.bones[nome + 'ForeArmTwist1Bind'].head_local) - c; dn /= np.linalg.norm(dn)
        for i in np.where((gd < L_manga) & (W[:, 0] * lado > 0))[0]:
            w = 1 - gd[i] / L_manga; w = w * w * (3 - 2 * w); wq[i] = w
            q = W[i] - c; t = q @ dn; rad = q - t * dn
            Wr[i] = c + t * dn + rad * (1 - encolhe_manga * w)
    mq = wq > 0; print('manga: sementes', int((gd == 0).sum()), 'pontos', int(mq.sum()), 'z', round(float(W[mq, 2].min()), 3), round(float(W[mq, 2].max()), 3), '|x| min', round(float(np.abs(W[mq, 0]).min()), 3))
    me.vertices.foreach_set('co', Wr.ravel()); me.update()     # o pano já nasce com a manga fechada e assenta daí
    cl = sim.modifiers.new('pano', 'CLOTH'); s = cl.settings
    s.quality = 10; s.mass = 0.15; s.tension_stiffness = 15; s.compression_stiffness = 15; s.shear_stiffness = 5; s.bending_stiffness = 0.3
    s.air_damping = 2.0; s.vertex_group_mass = 'preso'; s.pin_stiffness = 1.0
    cs = cl.collision_settings; cs.use_collision = True; cs.distance_min = 0.003; cs.use_self_collision = False
    cl.point_cache.frame_start = 1; cl.point_cache.frame_end = quadros
    obst = [bpy.data.objects['Digo_genies_6_pele'], bpy.data.objects['Digo_cabeca'], colb]
    for ob in obst:
        if not any(m.type == 'COLLISION' for m in ob.modifiers):
            m = ob.modifiers.new('colisao', 'COLLISION')
        ob.collision.thickness_outer = 0.004; ob.collision.cloth_friction = 5.0
    sc = bpy.context.scene; f0 = sc.frame_current
    for f in range(1, quadros + 1): sc.frame_set(f)
    dg = bpy.context.evaluated_depsgraph_get(); ev = sim.evaluated_get(dg)
    R = np.array([v.co[:] for v in ev.data.vertices])
    # alisa só o deslocamento do pano (Taubin: não encolhe); tira os amassados serrilhados da axila e da boca da manga
    Ed = np.array([e.vertices[:] for e in me.edges]); nW = len(W)
    grau = np.bincount(Ed.ravel(), minlength=nW).astype(float); grau[grau == 0] = 1
    Dd = R - W0
    for _ in range(12):
        for f_ in (0.5, -0.53):
            Sm = np.zeros_like(Dd); np.add.at(Sm, Ed[:, 0], Dd[Ed[:, 1]]); np.add.at(Sm, Ed[:, 1], Dd[Ed[:, 0]])
            Dd = Dd + f_ * (Sm / grau[:, None] - Dd)
    R = W0 + Dd
    # vinco da costura de baixo da manga (axila -> boca) fazia uma quina: alisa a POSIÇÃO só na faixa de baixo da manga
    zona = np.zeros(nW)
    for lado, nome in ((1, 'Left'), (-1, 'Right')):
        c_ = np.array(esq.matrix_world @ esq.data.bones[nome + 'ArmTwist1Bind'].head_local)
        dn_ = np.array(esq.matrix_world @ esq.data.bones[nome + 'ForeArmTwist1Bind'].head_local) - c_; dn_ /= np.linalg.norm(dn_)
        baixo = np.array([0, 0, -1.0]) - np.dot([0, 0, -1.0], dn_) * dn_; baixo /= np.linalg.norm(baixo)
        q_ = R - c_; t_ = q_ @ dn_; rad_ = q_ - np.outer(t_, dn_); rn = np.linalg.norm(rad_, axis=1)
        cos_baixo = (rad_ @ baixo) / np.maximum(rn, 1e-6)
        m_ = (R[:, 0] * lado > 0.12) & (gd < L_manga + 0.04) & (t_ > -0.01) & (rn < 0.16)
        zona[m_] = np.maximum(zona[m_], np.clip((cos_baixo[m_] - 0.2) / 0.4, 0, 1))
        # ponto da axila: onde a costura de baixo da manga encontra o tronco (menor t embaixo do braço)
        cand = np.where(m_ & (cos_baixo > 0.7))[0]
        if len(cand):
            A_ = R[cand[np.argmin(t_[cand])]]; dA = np.linalg.norm(R - A_, axis=1)
            zona = np.maximum(zona, np.clip(1 - (dA - 0.02) / 0.015, 0, 1))
    # barra de baixo: a simulação deixava a borda ondulada e serrilhada ("rasgada"); alisa toda a faixa de baixo
    zb_ = R[:, 2].min()
    zona = np.maximum(zona, np.clip((zb_ + 0.07 - R[:, 2]) / 0.03, 0, 1) * (R[:, 2] < 0.80))
    for _ in range(25):
        for f_ in (0.5, -0.53):
            Sm = np.zeros_like(R); np.add.at(Sm, Ed[:, 0], R[Ed[:, 1]]); np.add.at(Sm, Ed[:, 1], R[Ed[:, 0]])
            R = R + (f_ * zona)[:, None] * (Sm / grau[:, None] - R)
    # barra caindo reta: nos 8 cm de baixo cada coluna (ângulo em volta do tronco) fica com o raio de 8 cm acima;
    # escala radial por faixa (as duas camadas da bainha juntas), nunca a menos de 4 mm da bermuda
    from mathutils.bvhtree import BVHTree
    bo_ = bpy.data.objects['Bermuda_Digo_M']; mbo = bo_.data; mbo.calc_loop_triangles()
    Bq = np.array([v.co[:] for v in mbo.shape_keys.key_blocks['Digo'].data])
    bvb = BVHTree.FromPolygons([Vector(p) for p in Bq], [tuple(t.vertices) for t in mbo.loop_triangles])
    cxy = np.array([0.0, float(np.median(R[R[:, 2] < zb_ + 0.10, 1]))])
    H_ = 0.16; NA_ = 24; NZ_ = 8    # faixas de 15° x 2 cm (a malha é leve: faixa fina ficava vazia)
    faixa = R[:, 2] < zb_ + H_ + 0.01
    rel_ = R[:, :2] - cxy; rr = np.hypot(rel_[:, 0], rel_[:, 1]); th = np.arctan2(rel_[:, 1], rel_[:, 0])
    ia_ = ((th + np.pi) / (2 * np.pi) * NA_).astype(int) % NA_
    iz_ = np.clip(((R[:, 2] - zb_) / H_ * NZ_).astype(int), 0, NZ_)
    Sg = np.ones((NZ_ + 1, NA_))
    for a in range(NA_):
        topo_ = (ia_ == a) & (np.abs(R[:, 2] - (zb_ + H_)) < 0.012)
        if topo_.sum() < 2: continue
        r_top = np.percentile(rr[topo_], 90); ang_ = -np.pi + (a + 0.5) * 2 * np.pi / NA_
        dirv = Vector((np.cos(ang_), np.sin(ang_), 0.0))
        for z_ in range(NZ_ + 1):
            m_ = faixa & (ia_ == a) & (iz_ == z_)
            if m_.sum() < 2: continue
            zc = zb_ + (z_ + 0.5) * H_ / NZ_
            r_out = np.percentile(rr[m_], 90); r_in = np.percentile(rr[m_], 10)
            q_ = Vector((cxy[0], cxy[1], zc)); rb = 0.0
            for _ in range(6):
                loc_ = bvb.ray_cast(q_, dirv, 0.4)[0]
                if loc_ is None: break
                rb = float(np.hypot(loc_.x - cxy[0], loc_.y - cxy[1])); q_ = loc_ + dirv * 1e-4
            Sg[z_, a] = max(r_top / max(r_out, 1e-6), (rb + 0.004) / max(r_in, 1e-6) if rb > 0 else 0)
    for _ in range(4):
        Sg = (np.roll(Sg, 1, 1) + 2 * Sg + np.roll(Sg, -1, 1)) / 4
    # sem quina: de baixo para cima o raio (já com a escala acima) só pode diminuir aos poucos (35 % de inclinação)
    Rz = np.full((NZ_ + 1, NA_), np.nan)
    for a in range(NA_):
        for z_ in range(NZ_ + 1):
            m_ = faixa & (ia_ == a) & (iz_ == z_)
            if m_.sum() >= 2: Rz[z_, a] = np.percentile(rr[m_], 90) * Sg[z_, a]
    dzb_ = H_ / NZ_
    for a in range(NA_):
        col = Rz[:, a]
        for z_ in range(1, NZ_ + 1):
            if np.isnan(col[z_]) or np.isnan(col[z_ - 1]): continue
            alvo_ = col[z_ - 1] - 0.35 * dzb_
            if col[z_] < alvo_: Sg[z_, a] *= alvo_ / col[z_]; col[z_] = alvo_
    for _ in range(3):
        Sg = (np.roll(Sg, 1, 1) + 2 * Sg + np.roll(Sg, -1, 1)) / 4
        Sp = np.vstack([Sg[:1], Sg, Sg[-1:]]); Sg = (Sp[:-2] + 2 * Sp[1:-1] + Sp[2:]) / 4
    print('barra: maior abertura extra', round(float((Sg.max() - 1) * 100), 1), '%')
    # perfil de cada coluna alisado na altura (média de 6 cm): tira a saliência que a simulação deixava no quadril
    Rz2 = np.full((NZ_ + 1, NA_), np.nan); Rb2 = np.zeros((NZ_ + 1, NA_))
    for a in range(NA_):
        ang_ = -np.pi + (a + 0.5) * 2 * np.pi / NA_; dirv = Vector((np.cos(ang_), np.sin(ang_), 0.0))
        for z_ in range(NZ_ + 1):
            m_ = faixa & (ia_ == a) & (iz_ == z_)
            if m_.sum() >= 2: Rz2[z_, a] = np.percentile(rr[m_], 90) * Sg[z_, a]
            q_ = Vector((cxy[0], cxy[1], zb_ + (z_ + 0.5) * H_ / NZ_))
            for _ in range(6):
                loc_ = bvb.ray_cast(q_, dirv, 0.4)[0]
                if loc_ is None: break
                Rb2[z_, a] = float(np.hypot(loc_.x - cxy[0], loc_.y - cxy[1])); q_ = loc_ + dirv * 1e-4
    for a in range(NA_):
        col = Rz2[:, a]; ok_ = ~np.isnan(col)
        if ok_.sum() < 4: continue
        cz = np.interp(np.arange(NZ_ + 1), np.where(ok_)[0], col[ok_])
        k_ = 6; pad = np.pad(cz, k_, mode='edge'); lis = np.convolve(pad, np.ones(2 * k_ + 1) / (2 * k_ + 1), 'valid')
        lis = np.maximum(lis, Rb2[:, a] + 0.006)
        Sg[:, a] *= np.where(ok_, lis / np.where(ok_, col, 1.0), 1.0)
    wz = np.clip((zb_ + H_ - R[:, 2]) / 0.10, 0, 1); wz = wz * wz * (3 - 2 * wz) * faixa
    # escala interpolada (bilinear em ângulo e altura): sem degrau entre faixas
    fa_ = (th + np.pi) / (2 * np.pi) * NA_ - 0.5; a0 = np.floor(fa_).astype(int) % NA_; a1 = (a0 + 1) % NA_; ta = fa_ - np.floor(fa_)
    fz_ = np.clip((R[:, 2] - zb_) / H_ * NZ_ - 0.5, 0, NZ_); z0_ = np.floor(fz_).astype(int); z1_ = np.minimum(z0_ + 1, NZ_); tz = fz_ - z0_
    Sint = (Sg[z0_, a0] * (1 - ta) + Sg[z0_, a1] * ta) * (1 - tz) + (Sg[z1_, a0] * (1 - ta) + Sg[z1_, a1] * ta) * tz
    sv = 1 + (Sint - 1) * wz
    R[:, 0] = cxy[0] + rel_[:, 0] * sv; R[:, 1] = cxy[1] + rel_[:, 1] * sv
    # perfil de cada coluna = envoltório de fora (côncavo) da barra até a barriga, sobre a bermuda + 6 mm: a camiseta
    # passa reta por cima do degrau cós/quadril da bermuda em vez de copiá-lo (quina na lateral)
    ZT = 0.84; NZ3 = 12; NA3 = 24
    zs3 = np.linspace(zb_, ZT, NZ3 + 1); faixa3 = R[:, 2] < ZT + 0.02
    rel3 = R[:, :2] - cxy; rr3 = np.hypot(rel3[:, 0], rel3[:, 1]); th3 = np.arctan2(rel3[:, 1], rel3[:, 0])
    ia3 = ((th3 + np.pi) / (2 * np.pi) * NA3).astype(int) % NA3
    E3 = np.ones((NZ3 + 1, NA3))
    for a in range(NA3):
        ang_ = -np.pi + (a + 0.5) * 2 * np.pi / NA3; dirv = Vector((np.cos(ang_), np.sin(ang_), 0.0))
        pr = np.full(NZ3 + 1, np.nan)
        for k3, z3 in enumerate(zs3):
            m_ = faixa3 & (ia3 == a) & (np.abs(R[:, 2] - z3) < (ZT - zb_) / NZ3)
            if m_.sum() >= 2: pr[k3] = np.percentile(rr3[m_], 90)
            q_ = Vector((cxy[0], cxy[1], z3)); rb = 0.0
            for _ in range(6):
                loc_ = bvb.ray_cast(q_, dirv, 0.4)[0]
                if loc_ is None: break
                rb = float(np.hypot(loc_.x - cxy[0], loc_.y - cxy[1])); q_ = loc_ + dirv * 1e-4
            if rb > 0: pr[k3] = max(pr[k3] if not np.isnan(pr[k3]) else 0, rb + 0.006) if not np.isnan(pr[k3]) else np.nan
        ok_ = ~np.isnan(pr)
        if ok_.sum() < 3: continue
        P3 = np.c_[zs3[ok_], pr[ok_]]; hull = []
        for p in P3:                         # envoltório de cima (cadeia monótona)
            while len(hull) >= 2 and (hull[-1][0] - hull[-2][0]) * (p[1] - hull[-2][1]) - (hull[-1][1] - hull[-2][1]) * (p[0] - hull[-2][0]) >= 0:
                hull.pop()
            hull.append(p)
        hull = np.array(hull); Th = np.interp(zs3, hull[:, 0], hull[:, 1])
        orig = np.interp(zs3, zs3[ok_], np.array([np.percentile(rr3[faixa3 & (ia3 == a) & (np.abs(R[:, 2] - z3) < (ZT - zb_) / NZ3)], 90)
                                                  if (faixa3 & (ia3 == a) & (np.abs(R[:, 2] - z3) < (ZT - zb_) / NZ3)).sum() >= 2 else np.nan for z3 in zs3])[ok_])
        E3[:, a] = np.maximum(1.0, Th / np.maximum(orig, 1e-6))
    for _ in range(2):
        E3 = (np.roll(E3, 1, 1) + 2 * E3 + np.roll(E3, -1, 1)) / 4
    fa3 = (th3 + np.pi) / (2 * np.pi) * NA3 - 0.5; b0 = np.floor(fa3).astype(int) % NA3; b1 = (b0 + 1) % NA3; tb = fa3 - np.floor(fa3)
    fz3 = np.clip((R[:, 2] - zb_) / (ZT - zb_) * NZ3, 0, NZ3); c0 = np.floor(fz3).astype(int); c1 = np.minimum(c0 + 1, NZ3); tc = fz3 - c0
    E3i = (E3[c0, b0] * (1 - tb) + E3[c0, b1] * tb) * (1 - tc) + (E3[c1, b0] * (1 - tb) + E3[c1, b1] * tb) * tc
    w3 = np.clip((ZT + 0.03 - R[:, 2]) / 0.03, 0, 1)
    k3v = 1 + (E3i - 1) * w3
    R[:, 0] = cxy[0] + rel3[:, 0] * k3v; R[:, 1] = cxy[1] + rel3[:, 1] * k3v
    print('barra: envoltório, maior abertura', round(float((k3v.max() - 1) * 100), 1), '%')
    faixa = R[:, 2] < ZT + 0.02
    # cada ponto da faixa a >= 4 mm por fora da bermuda (raio do eixo para fora, última batida na bermuda)
    n_b = 0
    for i in np.where(faixa)[0]:
        d2 = R[i, :2] - cxy; rn_ = float(np.hypot(*d2))
        if rn_ < 1e-6: continue
        dirv = Vector((d2[0] / rn_, d2[1] / rn_, 0.0)); q_ = Vector((cxy[0], cxy[1], R[i, 2])); rb = 0.0
        for _ in range(6):
            loc_ = bvb.ray_cast(q_, dirv, 0.4)[0]
            if loc_ is None: break
            rb = float(np.hypot(loc_.x - cxy[0], loc_.y - cxy[1])); q_ = loc_ + dirv * 1e-4
        if rb > 0 and rn_ < rb + 0.006:              # 6 mm no ponto: entre os pontos (no triângulo) sobra >= 4 mm
            k_ = (rb + 0.006) / rn_; R[i, 0] = cxy[0] + d2[0] * k_; R[i, 1] = cxy[1] + d2[1] * k_; n_b += 1
    print('barra: afastados da bermuda', n_b)
    print('barra: escala radial min/max', round(float(sv.min()), 3), round(float(sv.max()), 3), 'pontos', int((np.abs(sv - 1) > 1e-3).sum()), '| Sg', round(float(np.nanmin(Sg)), 3), round(float(np.nanmax(Sg)), 3))
    # dobra de baixo da bainha (a linha que aparece): nivela pela linha mais baixa em cada ângulo; a correção vale para
    # toda a faixa da bainha e some em 4 cm
    rel2 = R[:, :2] - cxy; th2 = np.arctan2(rel2[:, 1], rel2[:, 0]); NB = 90
    ib = ((th2 + np.pi) / (2 * np.pi) * NB).astype(int) % NB
    baixa = np.full(NB, np.nan)
    for a in range(NB):
        m_ = (ib == a) & (R[:, 2] < zb_ + 0.05)
        if m_.any(): baixa[a] = R[m_, 2].min()
    ok_ = ~np.isnan(baixa); baixa[~ok_] = np.interp(np.where(~ok_)[0], np.where(ok_)[0], baixa[ok_], period=NB)
    nivel = float(np.median(baixa))
    # curva suave (até 3 ondulações por volta) ajustada à altura da dobra: o nivelamento não tem degrau entre faixas
    tc_ = (np.arange(NB) + 0.5) / NB * 2 * np.pi - np.pi
    Mf = np.column_stack([np.ones(NB)] + [f(k * tc_) for k in (1, 2, 3) for f in (np.cos, np.sin)])
    coef = np.linalg.lstsq(Mf[ok_], baixa[ok_], rcond=None)[0]; dzb = nivel - Mf @ coef
    wz2 = np.clip(1 - (R[:, 2] - zb_ - 0.05) / 0.04, 0, 1)    # bainha inteira (dobra, costura a ~3 cm) anda junta
    # ângulo com interpolação linear entre faixas (sem degrau)
    fa = (th2 + np.pi) / (2 * np.pi) * NB - 0.5; i0 = np.floor(fa).astype(int) % NB; i1 = (i0 + 1) % NB; fr = fa - np.floor(fa)
    R[:, 2] += (dzb[i0] * (1 - fr) + dzb[i1] * fr) * wz2
    # fileiras da bainha retas: na peça base cada fileira da barra tem altura constante; no Digo cada uma fica a mesma
    # distância da dobra em volta do corpo todo (a simulação deixava ondinhas que entortavam o pesponto)
    zbase = np.full(nW, np.nan); zbase[mapa] = P0[:, 2]
    zb0 = np.nanmin(zbase); faixa_b = (zbase < zb0 + 0.06) & ~np.isnan(zbase)
    alvo_z = nivel + (zbase - zb0)
    wb = np.clip(1 - (zbase - zb0 - 0.045) / 0.015, 0, 1)
    R[faixa_b, 2] = R[faixa_b, 2] * (1 - wb[faixa_b]) + alvo_z[faixa_b] * wb[faixa_b]
    print('barra: fileiras da bainha retas', int(faixa_b.sum()))
    print('barra: dobra de baixo nivelada; variação antes', round(float(baixa.max() - baixa.min()) * 1000, 1), 'mm')
    # borda da barra (laços de borda abaixo de zb_+3 cm): altura alisada ao longo do laço -> linha contínua, sem dente
    bmL = bmesh.new(); bmL.from_mesh(me); bmL.verts.ensure_lookup_table()
    feitos = set(); n_borda = 0
    for v0 in bmL.verts:
        if not v0.is_boundary or v0.index in feitos or R[v0.index, 2] > zb_ + 0.03: continue
        laco = [v0]; feitos.add(v0.index); atual_ = v0; ant = None
        while True:
            prox = [e.other_vert(atual_) for e in atual_.link_edges if e.is_boundary and e.other_vert(atual_) is not ant]
            if not prox or prox[0].index == v0.index: break
            ant, atual_ = atual_, prox[0]
            if atual_.index in feitos: break
            laco.append(atual_); feitos.add(atual_.index)
        idx_ = np.array([v.index for v in laco])
        if len(idx_) < 20: continue
        zz = R[idx_, 2].copy()
        for _ in range(40): zz = (np.roll(zz, 1) + 2 * zz + np.roll(zz, -1)) / 4
        dz = zz - R[idx_, 2]
        # a fileira de cima da bainha acompanha (mesma correção nos vizinhos de até 2 cm)
        for k_, i_ in enumerate(idx_):
            viz_ = np.where(np.linalg.norm(R[:, :2] - R[i_, :2], axis=1) < 0.006)[0]
            viz_ = viz_[np.abs(R[viz_, 2] - R[i_, 2]) < 0.02]
            R[viz_, 2] += dz[k_] * 0.5
            R[i_, 2] += dz[k_] * 0.5
        n_borda += len(idx_)
    bmL.free()
    print('axila e barra: pontos alisados', int((zona > 0).sum()), '| borda da barra', n_borda)
    # nada encosta na pele: a menos de 3 mm sai pela normal da pele
    from mathutils.bvhtree import BVHTree
    pe = bpy.data.objects['Digo_genies_6_pele']; mp = pe.data; mp.calc_loop_triangles()
    Sp = np.array([v.co[:] for v in mp.shape_keys.key_blocks['Digo'].data])
    bvp = BVHTree.FromPolygons([Vector(p) for p in Sp], [tuple(t.vertices) for t in mp.loop_triangles])
    n_saiu = 0
    for i, p in enumerate(R):
        loc, nor, _, dist = bvp.find_nearest(Vector(p))
        if loc is None or dist > 0.03: continue
        if (Vector(p) - loc).dot(nor) < 0.003: R[i] = np.array(loc + nor * 0.003); n_saiu += 1
    print('alisado; encostados na pele corrigidos', n_saiu)
    # e na bermuda (ponto mais perto, lado de fora = longe do eixo do corpo): pega o degrau cós/quadril, quase deitado
    n_bb = 0
    for _ in range(3):
        for i in np.where(R[:, 2] < 0.87)[0]:
            loc, nor, _, dist = bvb.find_nearest(Vector(R[i]))
            if loc is None or dist > 0.02: continue
            fora_ = Vector((loc.x - cxy[0], loc.y - cxy[1], 0.0)); nor = nor if nor.dot(fora_) >= 0 else -nor
            s_ = (Vector(R[i]) - loc).dot(nor)
            if s_ < 0.004: R[i] = np.array(loc + nor * 0.004); n_bb += 1
    print('afastados da bermuda (ponto mais perto)', n_bb)
    alvo = R[mapa].copy()
    # barra da manga (solta) segue só a boca da manga (gd < 3,5 cm): perto da axila ela pegava o tronco e fazia uma ponta
    boca = np.where(gd == 0)[0]; kdb = KDTree(len(boca))     # só a borda da boca: a barra é costurada nela
    for n_, i in enumerate(boca): kdb.insert(Vector(W0[i]), n_)
    kdb.balance()
    viz4 = [[(c_, int(boca[j_]), d_) for (c_, j_, d_) in kdb.find_n(Vector(p), 2)] if solto[i] else None for i, p in enumerate(C0)]
    for i in np.where(solto)[0]:            # segue o deslocamento médio (inverso da distância) dos 4 vizinhos do pano
        ws = np.array([1.0 / max(d_, 1e-4) for (_c, _j, d_) in viz4[i]]); js = [j for (_c, j, _d) in viz4[i]]
        alvo[i] = C0[i] + (ws[:, None] * (R[js] - W0[js])).sum(0) / ws.sum()
    sc.frame_set(f0)
    for ob in obst:
        for m in [m for m in ob.modifiers if m.type == 'COLLISION']: ob.modifiers.remove(m)
    bpy.data.objects.remove(sim); bpy.data.meshes.remove(me); bpy.data.objects.remove(colb); bpy.data.meshes.remove(mb)
    # leva para a malha base
    P = P0.copy()
    for _ in range(25):
        atual = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])
        if np.abs(alvo - atual).max() < 0.0003: break
        P = P + 0.6 * (alvo - atual)
        o.data.shape_keys.key_blocks['Base'].data.foreach_set('co', P.ravel()); o.data.vertices.foreach_set('co', P.ravel())
        deformar([o])
    fin = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])
    E = np.array([e.vertices[:] for e in o.data.edges])
    est = np.linalg.norm(fin[E[:, 0]] - fin[E[:, 1]], axis=1) / np.maximum(np.linalg.norm(C0[E[:, 0]] - C0[E[:, 1]], axis=1), 1e-6)
    return dict(mexida_max_mm=round(float(np.linalg.norm(alvo - C0, axis=1).max()) * 1000, 1), erro_base_mm=round(float(np.abs(fin - alvo).max()) * 1000, 2),
                esticao_max=round(float(est.max()), 2), encolhe_min=round(float(est.min()), 2),
                pior_aresta_z=round(float(fin[E[int(est.argmin())]][:, 2].mean()), 3), erro_onde=np.round(fin[int(np.abs(fin - alvo).max(1).argmax())], 3).tolist())



def levar_para_base(o, alvo, passos=25):
    """Malha base tal que, deformada como no jogo (deformar), dê 'alvo' no corpo do Digo. Devolve o erro (mm)."""
    P = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Base'].data])
    for _ in range(passos):
        atual = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])
        if np.abs(alvo - atual).max() < 0.0003: break
        P = P + 0.6 * (alvo - atual)
        o.data.shape_keys.key_blocks['Base'].data.foreach_set('co', P.ravel()); o.data.vertices.foreach_set('co', P.ravel())
        deformar([o])
    fin = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])
    print('levar_para_base', o.name, 'erro mm', round(float(np.abs(fin - alvo).max()) * 1000, 2), 'onde', np.round(fin[int(np.abs(fin - alvo).max(1).argmax())], 3).tolist())
    return round(float(np.abs(fin - alvo).max()) * 1000, 2)


def cordoes(folga_barra=0.02, z_no=0.80, folga_camiseta=0.005, baixo='Bermuda_Digo_M', cima='Camiseta_Digo_M'):
    """Cordões da bermuda do Digo (peças 7 ponteira, 8 cordão): o trecho pendurado encolhe até a ponta ficar 'folga_barra'
    acima da barra da camiseta e todo o cordão fica atrás da camiseta (a ref não mostra cordão). Só na bermuda do Digo."""
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    b = bpy.data.objects[baixo]; c = bpy.data.objects[cima]
    B = np.array([v.co[:] for v in b.data.shape_keys.key_blocks['Digo'].data]); alvo = B.copy()
    vals = np.array([x.value for x in b.data.attributes['peca'].data])
    vs = np.array(sorted({i for p in b.data.polygons if vals[p.index] in (7, 8) for i in p.vertices}))
    C = np.array([v.co[:] for v in c.data.shape_keys.key_blocks['Digo'].data]); c.data.calc_loop_triangles()
    bvc = BVHTree.FromPolygons([Vector(p) for p in C], [tuple(t.vertices) for t in c.data.loop_triangles])
    barra = C[(np.abs(C[:, 0]) < 0.04) & (C[:, 1] < 0), 2].min()
    zmin = B[vs, 2].min(); k = (z_no - (barra + folga_barra)) / (z_no - zmin)
    Q = B[vs].copy(); m = Q[:, 2] < z_no
    Q[m, 2] = z_no - (z_no - Q[m, 2]) * k
    atras = 0
    for n_, p in enumerate(Q):           # camiseta na frente do cordão: raio de frente para trás acha a camiseta
        loc = bvc.ray_cast(Vector((p[0], -0.5, p[2])), Vector((0, 1, 0)), 1.0)[0]
        if loc is not None and p[1] < loc.y + folga_camiseta:
            Q[n_, 1] = loc.y + folga_camiseta; atras += 1
    alvo[vs] = Q
    erro = levar_para_base(b, alvo)
    return dict(ponta_antes=round(float(zmin), 3), ponta_depois=round(float(Q[:, 2].min()), 3), barra=round(float(barra), 3), puxados_para_tras=atras, erro_base_mm=erro)


def desvirar(o, voltas=80):
    """Triângulos virados (tecido dobrado sobre si: aparece como pontinho escuro/claro) em relação à peça base: alisa só
    os pontos deles (e vizinhos) até não sobrar nenhum; leva para a base. Devolve antes/depois."""
    me = o.data; me.calc_loop_triangles(); T = np.array([t.vertices[:] for t in me.loop_triangles])
    B = np.array([v.co[:] for v in me.shape_keys.key_blocks['Base'].data]); F = np.array([v.co[:] for v in me.shape_keys.key_blocks['Digo'].data])
    def nrm(P):
        n = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    nb = nrm(B)
    Ed = np.array([e.vertices[:] for e in me.edges]); nV = len(F)
    grau = np.bincount(Ed.ravel(), minlength=nV).astype(float); grau[grau == 0] = 1
    viz = [[] for _ in range(nV)]
    for a, b in Ed: viz[a].append(b); viz[b].append(a)
    antes = int(((nb * nrm(F)).sum(1) < 0).sum()); P = F.copy()
    for _ in range(voltas):
        vir = np.where((nb * nrm(P)).sum(1) < 0)[0]
        if not len(vir): break
        vs = set(T[vir].ravel().tolist())
        for v in list(vs): vs.update(viz[v])
        vs = np.array(sorted(vs))
        Sm = np.zeros_like(P); np.add.at(Sm, Ed[:, 0], P[Ed[:, 1]]); np.add.at(Sm, Ed[:, 1], P[Ed[:, 0]])
        P[vs] += 0.5 * (Sm[vs] / grau[vs, None] - P[vs])
    depois = int(((nb * nrm(P)).sum(1) < 0).sum())
    erro = levar_para_base(o, P)
    return dict(virados_antes=antes, virados_depois=depois, erro_base_mm=erro, maior_mexida_mm=round(float(np.linalg.norm(P - F, axis=1).max()) * 1000, 1))


def bermuda_sob_camiseta(folga=0.008, minimo_pele=0.002, baixo='Bermuda_Digo_M', cima='Camiseta_Digo_M'):
    """Onde a camiseta cobre a bermuda (cós/quadril), a bermuda recolhe até ficar 'folga' por dentro da camiseta (a
    camiseta é mais leve: triângulos grandes passavam por cima de calombos da bermuda), nunca a menos de 2 mm da pele."""
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    def bvh_de(o):
        me = o.data; me.calc_loop_triangles(); P = np.array([v.co[:] for v in me.shape_keys.key_blocks['Digo'].data])
        return BVHTree.FromPolygons([Vector(p) for p in P], [tuple(t.vertices) for t in me.loop_triangles]), P
    bc, C = bvh_de(bpy.data.objects[cima]); bp, _S = bvh_de(bpy.data.objects['Digo_genies_6_pele'])
    b = bpy.data.objects[baixo]; B = np.array([v.co[:] for v in b.data.shape_keys.key_blocks['Digo'].data]); alvo = B.copy()
    zbar = C[:, 2].min(); n = 0
    for i, p in enumerate(B):
        if p[2] < zbar + 0.005: continue
        loc, nor, _, d = bc.find_nearest(Vector(p))
        if loc is None or d > 0.03: continue
        fora_ = Vector((loc.x, loc.y - 0.03, 0.0)); nor = nor if nor.dot(fora_) >= 0 else -nor
        s_ = (loc - Vector(p)).dot(nor)                    # quanto a bermuda está por dentro da camiseta
        if s_ >= folga: continue
        q = Vector(p) - nor * (folga - s_)
        lp, npl, _, dp = bp.find_nearest(q)
        if lp is not None:
            fp = Vector((lp.x, lp.y - 0.03, 0.0)); npl = npl if npl.dot(fp) >= 0 else -npl
            if (q - lp).dot(npl) < minimo_pele: q = lp + npl * minimo_pele
        alvo[i] = np.array(q); n += 1
    erro = levar_para_base(b, alvo)
    return dict(recolhidos=n, maior_mm=round(float(np.linalg.norm(alvo - B, axis=1).max()) * 1000, 1), erro_base_mm=erro)


def alisar_deformacao(o, voltas=25):
    """O corpo Heavy + campo do Digo desloca pontos vizinhos da malha reduzida de forma desigual (dobrinhas, listras com
    dente). Alisa só o DESLOCAMENTO (peça no Digo - peça base), Taubin (não encolhe): a peça mantém seus detalhes."""
    me = o.data; kb = me.shape_keys.key_blocks
    B = np.array([v.co[:] for v in kb['Base'].data]); F = np.array([v.co[:] for v in kb['Digo'].data])
    Ed = np.array([e.vertices[:] for e in me.edges]); grau = np.bincount(Ed.ravel(), minlength=len(F)).astype(float); grau[grau == 0] = 1
    D = F - B
    for _ in range(voltas):
        for f_ in (0.5, -0.53):
            Sm = np.zeros_like(D); np.add.at(Sm, Ed[:, 0], D[Ed[:, 1]]); np.add.at(Sm, Ed[:, 1], D[Ed[:, 0]])
            D = D + f_ * (Sm / grau[:, None] - D)
    alvo = B + D
    return dict(mexida_max_mm=round(float(np.linalg.norm(alvo - F, axis=1).max()) * 1000, 1), erro_base_mm=levar_para_base(o, alvo))


def calca_ate_tenis(o, z_alvo=0.07, z_joelho=0.36, folga=0.004):
    """Calça do catálogo no Digo terminava acima do tênis (pernas Heavy): abaixo do joelho a perna desce até a barra
    ficar em z_alvo (sobre o tênis), e nada fica dentro do tênis ou da pele (folga, pelo ponto mais perto)."""
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    me = o.data; C = np.array([v.co[:] for v in me.shape_keys.key_blocks['Digo'].data])
    zmin = C[:, 2].min(); k = (z_joelho - z_alvo) / (z_joelho - zmin)
    m = C[:, 2] < z_joelho
    C[m, 2] = z_joelho - (z_joelho - C[m, 2]) * k
    def bvh_de(nome):
        ob = bpy.data.objects[nome]; mm = ob.data; mm.calc_loop_triangles()
        P = np.array([v.co[:] for v in mm.shape_keys.key_blocks['Digo'].data])
        return BVHTree.FromPolygons([Vector(p) for p in P], [tuple(t.vertices) for t in mm.loop_triangles])
    n_ = 0
    for nome in ('Tenis_Digo_M', 'Digo_genies_6_pele'):
        bv = bvh_de(nome)
        for _ in range(3):
            for i in np.where(C[:, 2] < 0.25)[0]:
                loc, nor, _, d = bv.find_nearest(Vector(C[i]))
                if loc is None or d > 0.03: continue
                fora = Vector((C[i][0] - (0.061 if C[i][0] > 0 else -0.061), C[i][1] - 0.03, 0.0)); nor = nor if nor.dot(fora) >= 0 or nome != 'Tenis_Digo_M' else -nor
                if (Vector(C[i]) - loc).dot(nor) < folga: C[i] = np.array(loc + nor * folga); n_ += 1
    erro = levar_para_base(o, C)
    return dict(barra_antes=round(float(zmin), 3), barra_depois=round(float(C[:, 2].min()), 3), empurrados=n_, erro_base_mm=erro)


def vals_v(me, vals):
    """peça (tag) por vértice: a da primeira face que usa o vértice."""
    out = np.full(len(me.vertices), -1)
    for p in me.polygons:
        for i in p.vertices:
            if out[i] < 0: out[i] = vals[p.index]
    return out


def ziper_reto(o, tags=(1, 7)):
    """Zíper do moletom: faixa e dentes (peças 1 e 7) com o x da peça base (reto, no meio) e alisados na altura."""
    me = o.data; kb = me.shape_keys.key_blocks
    B = np.array([v.co[:] for v in kb['Base'].data]); C = np.array([v.co[:] for v in kb['Digo'].data])
    vals = np.array([x.value for x in me.attributes['peca'].data])
    zv = np.array(sorted({i for p in me.polygons if vals[p.index] in tags for i in p.vertices}))
    zv = zv[np.abs(B[zv, 0]) < 0.03]                 # só a faixa do meio (as ponteiras dos cordões também são metal)
    C[zv, 0] = B[zv, 0]
    Ed = np.array([e.vertices[:] for e in me.edges]); grau = np.bincount(Ed.ravel(), minlength=len(C)).astype(float); grau[grau == 0] = 1
    w = np.zeros(len(C)); w[zv] = 1.0
    for _ in range(20):
        for f_ in (0.5, -0.53):
            Sm = np.zeros_like(C); np.add.at(Sm, Ed[:, 0], C[Ed[:, 1]]); np.add.at(Sm, Ed[:, 1], C[Ed[:, 0]])
            Dl = Sm / grau[:, None] - C; Dl[:, 0] = 0
            C = C + (f_ * w)[:, None] * Dl
    # zíper sobre a frente do moletom: na peça base mede quanto cada ponto do zíper fica à frente da linha da frente
    # do tecido (|x| < 5 cm, menor y por faixa de 1 cm de altura); no Digo põe na linha da frente dele + essa altura
    # bordas dos painéis junto do zíper (|x| < 5 cm): alisa a posição (tirava dobras escuras ao lado do zíper)
    vv = vals_v(me, vals)
    # (painel E bolsos, com queda suave de 5 a 8 cm: corte seco em 5 cm só no painel fazia talho no canto do bolso)
    wp_ = np.clip((0.08 - np.abs(B[:, 0])) / 0.03, 0, 1) * np.isin(vv, (0, 3))
    for _ in range(15):
        for f_ in (0.5, -0.53):
            Sm = np.zeros_like(C); np.add.at(Sm, Ed[:, 0], C[Ed[:, 1]]); np.add.at(Sm, Ed[:, 1], C[Ed[:, 0]])
            Dl = Sm / grau[:, None] - C; Dl[:, 0] = 0
            C = C + (f_ * wp_)[:, None] * Dl
    tec = np.array(sorted(set(range(len(C))) - set(zv.tolist())))
    # frente medida no tecido, nos bolsos (3) e na ribana da barra (12): só com o tecido o zíper sumia atrás dos bolsos
    # e ficava solto na frente da ribana
    tec = tec[(np.abs(B[tec, 0]) < 0.03) & np.isin(vv[tec], (0, 3, 12))]
    def frente(P, idx):
        zs = np.arange(P[idx, 2].min(), P[idx, 2].max() + 0.01, 0.01); yf = np.full(len(zs), np.nan)
        for k_, z_ in enumerate(zs):
            m_ = np.abs(P[idx, 2] - z_) < 0.008
            if m_.any(): yf[k_] = P[idx][m_, 1].min()
        ok_ = ~np.isnan(yf); yf = np.interp(zs, zs[ok_], yf[ok_])
        yf = np.minimum.reduce([np.roll(yf, k) for k in (-1, 0, 1)])     # a borda mais à frente (sem alisar para trás)
        return lambda z: np.interp(z, zs, yf)
    fb, fd = frente(B, tec), frente(C, tec)
    dentes = vv[zv] == 7                                    # dentes (metal) 1,5 mm à frente da fita (brigavam por cima)
    C[zv, 1] = fd(C[zv, 2]) - np.where(dentes, 0.0035, 0.002); n_ = len(zv)
    erro = levar_para_base(o, C)
    return dict(pontos=len(zv), a_frente=n_, erro_base_mm=erro)


def bolsos_no_painel(o, tag=3, base_tag=0):
    """Bolsos do moletom (peça 3) assentados no painel da frente: cada ponto do bolso fica sobre o ponto do painel mais
    perto com a mesma folga da peça original (a barra côncava amassava os cantos de baixo e fazia vinco escuro)."""
    from mathutils import Vector
    from mathutils.kdtree import KDTree
    me = o.data; kb = me.shape_keys.key_blocks
    B = np.array([v.co[:] for v in kb['Base'].data]); C = np.array([v.co[:] for v in kb['Digo'].data])
    vals = np.array([x.value for x in me.attributes['peca'].data]); vv = vals_v(me, vals)
    bol = np.where(vv == tag)[0]; pan = np.where(vv == base_tag)[0]
    kd = KDTree(len(pan))
    for n_, i in enumerate(pan): kd.insert(Vector(B[i]), n_)
    kd.balance()
    antes = C[bol].copy()
    for i in bol:
        viz = kd.find_n(Vector(B[i]), 4)
        ws = np.array([1 / max(d_, 1e-4) for (_c, _j, d_) in viz]); js = [pan[j] for (_c, j, _d) in viz]
        C[i] = (ws[:, None] * (C[js] + (B[i] - B[js]))).sum(0) / ws.sum()
    mov = np.linalg.norm(C[bol] - antes, axis=1)
    erro = levar_para_base(o, C)
    return dict(pontos=len(bol), moveu_max_mm=round(float(mov.max()) * 1000, 1), moveu_medio_mm=round(float(mov.mean()) * 1000, 1), erro_base_mm=erro)


def dobras_frente(o, caixa=((-0.16, 0.16), (-1.0, 0.0), (0.72, 0.90))):
    """Dobras da frente (painel + bolsos) que a peça base não tem: maior ângulo entre faces vizinhas no Digo menos o da
    base, na caixa (x, y, z). Devolve os piores (graus, centro)."""
    me = o.data; kb = me.shape_keys.key_blocks
    B = np.array([v.co[:] for v in kb['Base'].data]); C = np.array([v.co[:] for v in kb['Digo'].data])
    def nf(P):
        out = []
        for p in me.polygons:
            v = P[list(p.vertices)]; n = np.cross(v[1] - v[0], v[2] - v[0]); out.append(n / max(np.linalg.norm(n), 1e-12))
        return np.array(out)
    nb, nc = nf(B), nf(C)
    cen = np.array([C[list(p.vertices)].mean(0) for p in me.polygons])
    (x0, x1), (y0, y1), (z0, z1) = caixa
    res = []
    for e_, (a, b) in enumerate(me.edge_keys if False else []): pass
    from collections import defaultdict
    fe = defaultdict(list)
    for p in me.polygons:
        for k_ in p.edge_keys: fe[k_].append(p.index)
    for k_, fs in fe.items():
        if len(fs) != 2: continue
        a, b = fs; c = (cen[a] + cen[b]) / 2
        if not (x0 < c[0] < x1 and y0 < c[1] < y1 and z0 < c[2] < z1): continue
        ab = np.degrees(np.arccos(np.clip(nb[a] @ nb[b], -1, 1))); ac = np.degrees(np.arccos(np.clip(nc[a] @ nc[b], -1, 1)))
        res.append((ac - ab, c, k_))
    res.sort(key=lambda r: -r[0])
    return res


def alisar_frente(o, caixa=((-0.16, 0.16), (-1.0, 0.0), (0.72, 0.90)), voltas=30, limite=12.0):
    """Alisa o deslocamento só em volta das dobras novas da frente (> limite graus a mais que a base), queda em 3 cm."""
    me = o.data; kb = me.shape_keys.key_blocks
    B = np.array([v.co[:] for v in kb['Base'].data]); C = np.array([v.co[:] for v in kb['Digo'].data])
    ruins = [r for r in dobras_frente(o, caixa) if r[0] > limite]
    if not ruins: return dict(dobras=0)
    pts = np.array([r[1] for r in ruins])
    d = np.min(np.linalg.norm(C[:, None, :] - pts[None, ::max(1, len(pts) // 200), :], axis=2), axis=1)
    w = np.clip(1 - d / 0.03, 0, 1) ** 2
    Ed = np.array([e.vertices[:] for e in me.edges]); grau = np.bincount(Ed.ravel(), minlength=len(C)).astype(float); grau[grau == 0] = 1
    D = C - B
    for _ in range(voltas):
        for f_ in (0.5, -0.53):
            Sm = np.zeros_like(D); np.add.at(Sm, Ed[:, 0], D[Ed[:, 1]]); np.add.at(Sm, Ed[:, 1], D[Ed[:, 0]])
            D = D + (f_ * w)[:, None] * (Sm / grau[:, None] - D)
    erro = levar_para_base(o, B + D)
    return dict(dobras=len(ruins), pior_graus=round(float(ruins[0][0]), 1), onde=np.round(ruins[0][1], 3).tolist(), erro_base_mm=erro)


def painel_atras_do_bolso(o, tag=3, base_tag=0, folga=0.0015):
    """O painel da frente debaixo do bolso não pode passar à frente dele (aparecia como talho escuro no bolso): cada
    ponto do painel coberto pelo bolso (na peça base) fica atrás da superfície do bolso no Digo, pelo raio para a frente."""
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    me = o.data; kb = me.shape_keys.key_blocks
    B = np.array([v.co[:] for v in kb['Base'].data]); C = np.array([v.co[:] for v in kb['Digo'].data])
    vals = np.array([x.value for x in me.attributes['peca'].data])
    fb = [list(p.vertices) for p in me.polygons if vals[p.index] == tag]
    tris = [(f[0], f[k], f[k + 1]) for f in fb for k in range(1, len(f) - 1)]
    bvB = BVHTree.FromPolygons([Vector(p) for p in B], tris); bvC = BVHTree.FromPolygons([Vector(p) for p in C], tris)
    vv = vals_v(me, vals); pan = np.where(vv == base_tag)[0]
    frente = Vector((0, -1, 0)); n_ = 0; maior = 0.0
    for i in pan:
        h = bvB.ray_cast(Vector(B[i]) + Vector((0, 0.01, 0)), frente, 0.03)       # coberto pelo bolso na base?
        if h[0] is None: continue
        hc = bvC.ray_cast(Vector(C[i]) + Vector((0, 0.03, 0)), frente, 0.06)
        if hc[0] is None: continue
        ylim = hc[0][1] + folga                                                      # atrás = y maior
        if C[i, 1] < ylim:
            maior = max(maior, ylim - C[i, 1]); C[i, 1] = ylim; n_ += 1
    erro = levar_para_base(o, C)
    return dict(painel_na_frente=n_, maior_mm=round(maior * 1000, 1), erro_base_mm=erro)
