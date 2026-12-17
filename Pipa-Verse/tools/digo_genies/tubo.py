# 29/10/2026 — pescoço do Digo modelado como UM tubo, soldado na borda da cabeça (sem degrau, sem pedaço sobreposto à vista).
# O pescoço do Genies não é um tubo: é frente e nuca na peça da cabeça (pele 3) + laterais no corpo (pele 6), sobrepostas.
# Aqui: a peça de cabeça do Genies sai INTEIRA; o tubo novo nasce dos próprios vértices da borda da cabeça do Digo, desce em
# curva até o contorno do pescoço do Genies (medido ângulo a ângulo nas duas peles) e termina por baixo da pele dos ombros.
import bpy, bmesh, numpy as np, math
from mathutils import Matrix, Vector
import cabeca_meshy as CM, pescoco as PC, unir as UN

Z_CORTE = 1.205          # (referência) altura média do corte da cabeça do Meshy


def z_corte(x, y):
    """Corte curvo da cabeça do Meshy (medido 29/10): na frente a gola vai até 1,155 e o queixo começa em 1,19 -> corta a
    1,175; dos lados e atrás a gola sobe até 1,21 -> corta a 1,222. Um plano raspava o queixo e deixava dentes."""
    th = abs(math.degrees(math.atan2(x, -(y - 0.01))))
    return 1.175 + 0.047 * min(1.0, th / 85.0) ** 0.8


TRIS_CABECA = 90000   # 30/10: 32 mil deixava o cabelo em lascas pontudas (o Digo antigo tinha 64 mil só no cabelo)
CONE = 0.0   # o corte sobe 0,8 mm por mm de afastamento do eixo do pescoço: cruza a parte de baixo da mandíbula em ângulo


def h_corte(p):
    r = math.hypot(p.x, p.y - 0.01)
    return p.z - z_corte(p.x, p.y) - CONE * max(0.0, r - 0.062)


def cortar_curvo(bm):
    for v in bm.verts:
        v.co.z = h_corte(v.co)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 0), plane_no=(0, 0, 1), clear_inner=True)
    for v in bm.verts:
        r = math.hypot(v.co.x, v.co.y - 0.01)
        v.co.z = v.co.z + z_corte(v.co.x, v.co.y) + CONE * max(0.0, r - 0.062)
Z_GENIES_TOPO = 1.180    # daqui para baixo o tubo segue o pescoço do Genies
Z_BASE = 1.120           # fim do tubo (dentro do corpo / debaixo da regata e da pele dos ombros)
ANEIS_CURVA = 6
ANEIS_RETO = 5
DENTRO = 0.0012          # o tubo passa 1,2 mm por dentro da pele do corpo onde ela existe


def amostras(obj, nome_key='Digo', dens=4):
    """Pontos na superfície (vértices + pontos dentro dos triângulos), posições da forma do Digo."""
    P = np.array([v.co[:] for v in obj.data.shape_keys.key_blocks[nome_key].data])
    pts = [P]
    tri = np.array([p.vertices[:3] for p in obj.data.polygons if len(p.vertices) >= 3])
    for a in np.linspace(0.15, 0.85, dens):
        for b in np.linspace(0.15, 0.85, dens):
            if a + b > 1: continue
            pts.append(P[tri[:, 0]] * (1 - a - b) + P[tri[:, 1]] * a + P[tri[:, 2]] * b)
    return np.vstack(pts)


def fazer():
    for o in list(bpy.data.objects):
        if o.name.startswith('tmp_cab'): bpy.data.objects.remove(o, do_unlink=True)   # sobra de rodada que falhou
    # ---------- cabeça (preparação igual: solda, reduz, plano, desloca) — reaproveita o unir.py até o bmesh da cabeça
    mo = bpy.data.objects['Molde_Digo']; mo.matrix_world = Matrix()
    cor0 = CM.cor_vertices(mo.data)
    img0 = [n.image for m in mo.data.materials for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image and not any(k in n.image.name.lower() for k in ('normal', 'metal', 'rough'))][0]
    W0, H0 = img0.size; px0 = np.array(img0.pixels[:], dtype=np.float32).reshape(H0, W0, 4)
    camiseta = (cor0[:, 1] < cor0[:, 0] * 0.30) & (cor0[:, 2] < cor0[:, 0] * 0.40) & (cor0[:, 0] > 0.30)
    bm = bmesh.new(); bm.from_mesh(mo.data); bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < 1.13], context='VERTS')   # sem filtro de cor: ele comia a pele sombreada e deixava dentes
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0002)
    # corta no plano ANTES de reduzir (a redução perto do corte deixava o queixo serrilhado)
    cortar_curvo(bm)
    bm.verts.ensure_lookup_table()
    vistos = set(); ilhas = []
    for v in bm.verts:
        if v in vistos: continue
        pilha = [v]; ilha = []; vistos.add(v)
        while pilha:
            a_ = pilha.pop(); ilha.append(a_)
            for e in a_.link_edges:
                b_ = e.other_vert(a_)
                if b_ not in vistos: vistos.add(b_); pilha.append(b_)
        ilhas.append(ilha)
    maior = max(ilhas, key=len)
    # pedaços soltos: saem os baixos e os pequenos que não são cabelo (lascas de gola perto da mandíbula/orelha)
    uvb = bm.loops.layers.uv.active
    def escuro(il):
        cs = []
        for v in il[:60]:
            for l in v.link_loops[:1]:
                u, w_ = l[uvb].uv; cs.append(px0[min(H0 - 1, int(w_ * H0)), min(W0 - 1, int(u * W0)), :3])
        return len(cs) > 0 and np.mean(cs) < 0.18
    bmesh.ops.delete(bm, geom=[v for il in ilhas if il is not maior and (min(x.co.z for x in il) < 1.25 or (len(il) < 3000 and min(x.co.z for x in il) < 1.34 and not escuro(il))) for v in il], context='VERTS')
    # rebarbas da mandíbula (dobras do próprio Meshy onde a gola encostava): tira triângulo dobrado (normal contra as vizinhas)
    # e alisa a faixa da mandíbula/pescoço com a borda do corte presa
    bm.normal_update()
    dobra = []
    for f in bm.faces:
        c = f.calc_center_median()
        if h_corte(c) > 0.07: continue
        viz = {g for e in f.edges for g in e.link_faces if g is not f}
        if viz and sum(f.normal.dot(g.normal) for g in viz) / len(viz) < 0.0: dobra.append(f)
    bmesh.ops.delete(bm, geom=dobra, context='FACES')
    soltos = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=soltos, context='VERTS')
    faixa = [v for v in bm.verts if h_corte(v.co) < 0.065 and not v.is_boundary]
    # (a) as dobras da mandíbula achatam com alisamento simples forte (borda do corte fora, então ela não sobe);
    # (b) depois um Laplaciano que devolve o volume das bochechas
    for _ in range(60):
        bmesh.ops.smooth_vert(bm, verts=faixa, factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    for _ in range(10):
        bmesh.ops.smooth_laplacian_vert(bm, verts=faixa, lambda_factor=0.4, lambda_border=0.0, use_x=True, use_y=True, use_z=True, preserve_volume=True)
    # buracos deixados pelos triângulos dobrados (fora do corte) são fechados
    bur = [e for e in bm.edges if e.is_boundary and min(h_corte(v.co) for v in e.verts) > 0.002]
    if bur: bmesh.ops.holes_fill(bm, edges=bur, sides=12)
    me = bpy.data.meshes.new('tmp_cab'); bm.to_mesh(me); bm.free()
    for m in mo.data.materials: me.materials.append(m)
    tmp = bpy.data.objects.new('tmp_cab', me); bpy.context.scene.collection.objects.link(tmp)
    # faixa de 4 cm junto ao corte protegida na redução
    gp = tmp.vertex_groups.new(name='protege')
    # cabelo (escuro na textura) meio protegido: os cachos ficam redondos
    import cabeca_meshy as CM_
    corc = CM_.cor_vertices(me)
    gp.add([i for i in range(len(me.vertices)) if corc[i].mean() < 0.16], 0.6, 'REPLACE')
    # rosto (frente) e orelhas também (nariz e orelha ficavam facetados)
    for v in me.vertices:
        p_ = v.co
        if (p_.y < -0.06 and 1.20 < p_.z < 1.42) or (abs(p_.x) > 0.10 and 1.27 < p_.z < 1.40 and -0.02 < p_.y < 0.06):
            gp.add([v.index], 0.6, 'REPLACE')
    gp.add([v.index for v in me.vertices if h_corte(v.co) < 0.04], 1.0, 'REPLACE')
    # olhos protegidos também (as pálpebras vão ser recortadas e animadas: precisam de malha fina)
    for cx in (0.0504, -0.0556):
        for v in me.vertices:
            d_ = (v.co - Vector((cx, -0.133, 1.3600))).length
            if d_ < 0.055:   # proteção some aos poucos (corte seco deixava uma costura tracejada na bochecha)
                w_ = 1.0 if d_ < 0.030 else (0.055 - d_) / 0.025
                gp.add([v.index], max(w_, 0.0), 'REPLACE')
    bpy.context.view_layer.objects.active = tmp
    for o in bpy.context.view_layer.objects: o.select_set(False)
    tmp.select_set(True)
    md = tmp.modifiers.new('Reduzir', 'DECIMATE'); md.ratio = min(1.0, TRIS_CABECA / max(1, sum(len(p.vertices) - 2 for p in me.polygons)))
    md.vertex_group = 'protege'; md.invert_vertex_group = True; md.vertex_group_factor = 10.0
    bpy.ops.object.modifier_apply(modifier=md.name)
    bm = bmesh.new(); bm.from_mesh(tmp.data)
    # pesos que vieram do esqueleto do Meshy (índices de grupos que não existem aqui) saem; os do Digo são postos no fim
    for lay in list(bm.verts.layers.deform): bm.verts.layers.deform.remove(lay)
    bm.verts.layers.deform.new()   # camada nova e vazia já aqui (criar camada depois invalida os vértices guardados)
    bmesh.ops.transform(bm, matrix=Matrix.Translation(PC.DESLOC), verts=bm.verts[:])
    zc = Z_CORTE + PC.DESLOC.z
    laco = [l for l, f in UN.lacos(bm, lambda e: all(abs(h_corte(v.co - PC.DESLOC)) < 3e-4 for v in e.verts)) if f]
    laco = max(laco, key=len)
    # cor de pele limpa para o tubo: UV de um vértice da cabeça com a cor mediana da pele
    uvl = bm.loops.layers.uv.active
    corh = None
    # ---------- contorno do pescoço do Genies (peça da cabeça + corpo), por ângulo e altura
    S = np.vstack([amostras(bpy.data.objects['Digo_genies_3_pele']), amostras(bpy.data.objects['Digo_genies_6_pele'])])
    S6 = amostras(bpy.data.objects['Digo_genies_6_pele'])
    cen = np.array([v.co[:2] for v in laco]).mean(0)
    sel = S[(S[:, 2] > Z_BASE - 0.01) & (S[:, 2] < Z_GENIES_TOPO + 0.012)]
    sel = sel[np.hypot(sel[:, 0] - cen[0], sel[:, 1] - cen[1]) < 0.10]
    ang_s = np.arctan2(sel[:, 0] - cen[0], -(sel[:, 1] - cen[1])); rad_s = np.hypot(sel[:, 0] - cen[0], sel[:, 1] - cen[1])
    def raio(th, z, faixa=0.004):
        d = np.abs(np.angle(np.exp(1j * (ang_s - th))))
        m = (d < math.radians(10)) & (np.abs(sel[:, 2] - z) < faixa)
        return float(rad_s[m].max()) if m.any() else None
    # ---------- tubo: uma coluna por vértice da borda da cabeça
    zs_reto = np.linspace(Z_GENIES_TOPO, Z_BASE, ANEIS_RETO + 1)
    # raio por coluna e altura, alisado em volta do pescoço (senão o tubo fica listrado)
    R = []
    for v in laco:
        th = math.atan2(v.co.x - cen[0], -(v.co.y - cen[1]))
        rs = []
        for z in zs_reto:
            r = raio(th, z)
            rs.append(r if r is not None else (rs[-1] if rs else 0.05))
        R.append(rs)
    R = np.array(R)
    for _ in range(30): R = (np.roll(R, 1, 0) + 2 * R + np.roll(R, -1, 0)) / 4
    for _ in range(3): R[:, 1:-1] = (R[:, :-2] + 2 * R[:, 1:-1] + R[:, 2:]) / 4
    DA = []
    for v in laco:
        sobe = [e.other_vert(v) for e in v.link_edges if not e.other_vert(v).is_boundary]
        DA.append((v.co - sum((x.co for x in sobe), Vector()) / len(sobe)).normalized() if sobe else Vector((0, 0, -1)))
    DA = np.array([d[:] for d in DA])
    for _ in range(25): DA = (np.roll(DA, 1, 0) + 2 * DA + np.roll(DA, -1, 0)) / 4
    DA /= np.linalg.norm(DA, axis=1)[:, None]
    colunas = []
    for kcol, v in enumerate(laco):
        th = math.atan2(v.co.x - cen[0], -(v.co.y - cen[1]))
        rs = R[kcol] - DENTRO
        dirr = np.array([math.sin(th), -math.cos(th)])
        pts_reto = [Vector((cen[0] + dirr[0] * r, cen[1] + dirr[1] * r, z)) for r, z in zip(rs, zs_reto)]
        # curva da borda da cabeça até o topo do trecho reto (Hermite: sai da cabeça descendo pela superfície dela,
        # chega no pescoço do Genies descendo pela direção dele)
        A = v.co.copy()
        dA = Vector(DA[kcol])
        B = pts_reto[0]; dB = (pts_reto[1] - pts_reto[0]).normalized()
        L = (A - B).length * 0.8
        curva = []
        for i in range(1, ANEIS_CURVA):
            s = i / ANEIS_CURVA
            h00 = 2 * s ** 3 - 3 * s ** 2 + 1; h10 = s ** 3 - 2 * s ** 2 + s; h01 = -2 * s ** 3 + 3 * s ** 2; h11 = s ** 3 - s ** 2
            curva.append(A * h00 + dA * (L * h10) + B * h01 + dB * (L * h11))
        colunas.append((v, curva + pts_reto))
    melhor = 0.0
    # ---------- monta no mesmo bmesh da cabeça (soldado na borda)
    dfl = bm.verts.layers.deform.active
    aneis = [[c[0]] for c in colunas]
    for k, (v, pts) in enumerate(colunas):
        for p in pts: aneis[k].append(bm.verts.new(p))
    n = len(aneis); m = len(aneis[0])
    novas = []
    for k in range(n):
        a, b = aneis[k], aneis[(k + 1) % n]
        for i in range(m - 1):
            try: novas.append(bm.faces.new([a[i], b[i], b[i + 1], a[i + 1]]))
            except ValueError: pass
    for f in novas:
        f.smooth = True; f.material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    # ---------- objeto
    old = bpy.data.objects.get('Digo_pele')
    if old: bpy.data.objects.remove(old)
    col = bpy.data.collections['Digo_cabeca']
    for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True)
    mf = bpy.data.meshes.new('Digo_cabeca'); bm.to_mesh(mf)
    cab_mat = bpy.data.materials.get('Digo_cabeca') or tmp.data.materials[0]
    mp = bpy.data.materials.get('Digo_pescoco') or bpy.data.materials.new('Digo_pescoco'); mp.use_nodes = True
    bc_ = bpy.data.objects['Digo_genies_6_pele'].data.materials[0].node_tree.nodes['Principled BSDF']
    b2 = mp.node_tree.nodes['Principled BSDF']; b2.inputs['Base Color'].default_value = bc_.inputs['Base Color'].default_value[:]
    b2.inputs['Roughness'].default_value = bc_.inputs['Roughness'].default_value
    mf.materials.append(cab_mat); mf.materials.append(mp)
    ob = bpy.data.objects.new('Digo_cabeca', mf); col.objects.link(ob)
    # pesos: cabeça = FaceBind; tubo: FaceBind em cima -> pesos do corpo/pescoço do Genies embaixo (pelo vizinho mais perto)
    g3, g6 = bpy.data.objects['Digo_genies_3_pele'], bpy.data.objects['Digo_genies_6_pele']
    fontes = []
    for o in (g3, g6):
        P = np.array([x.co[:] for x in o.data.shape_keys.key_blocks['Digo'].data])
        for vv in o.data.vertices:
            if Z_BASE - 0.03 < P[vv.index, 2] < Z_GENIES_TOPO + 0.03:
                fontes.append((P[vv.index], [(o.vertex_groups[g.group].name, g.weight) for g in vv.groups]))
    from mathutils.kdtree import KDTree
    kd = KDTree(len(fontes))
    for i, (p, _) in enumerate(fontes): kd.insert(p, i)
    kd.balance()
    grupos = {}
    def grupo(nm):
        if nm not in grupos: grupos[nm] = ob.vertex_groups.get(nm) or ob.vertex_groups.new(name=nm)
        return grupos[nm]
    nv_cab = len(mf.vertices) - sum(len(p) for _, p in colunas)
    for vv in mf.vertices:
        z = vv.co.z
        t = min(1.0, max(0.0, (z - Z_GENIES_TOPO) / (1.19 - Z_GENIES_TOPO))) if vv.index >= nv_cab else 1.0
        t = t * t * (3 - 2 * t)
        if t > 0: grupo('FaceBind').add([vv.index], t, 'REPLACE')
        if t < 1:
            _, j, _ = kd.find(vv.co)
            for nm, w in fontes[j][1]: grupo(nm).add([vv.index], w * (1 - t), 'ADD')
    arm = bpy.data.objects['Esq_Digo_genies']; ob.parent = arm
    mdf = ob.modifiers.new('Esqueleto', 'ARMATURE'); mdf.object = arm
    bpy.data.objects.remove(tmp, do_unlink=True); bm.free()
    g3.hide_set(True); g3.hide_render = True
    g6.hide_set(False); g6.hide_render = False
    return dict(colunas=n, aneis=m, faces=len(mf.polygons), uv_pele_dif=round(float(melhor), 3))
