# 30/10/2026 — olhos do Digo mexendo e piscando como os do Genies (pedido do Eduardo).
# Na cabeça do Meshy o olho é pintado na pele. Aqui:
#  1. a calota do olho (branco/íris/pupila, sobre a esfera ajustada à curvatura do olho) sai da pele -> abertura das pálpebras;
#  2. entra um globo (esfera) atrás da abertura, com o UV copiado da calota (a pintura do olho é a mesma do Digo);
#  3. formas com os nomes do Genies, que o ExpressaoFacial do jogo já usa:
#     EYES_LOOK_LEFT/RIGHT/UP/DOWN_L/_R (o globo gira) e EYES_CLOSED_L/_R (pálpebra de cima desce girando por cima do
#     globo, a de baixo sobe um pouco, e as duas se encontram).
import bpy, bmesh, numpy as np, math
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

ANG_LADO = math.radians(28)
ANG_CIMA = math.radians(18)
ANG_BAIXO = math.radians(22)
BAIXO_SOBE = 0.28          # parte do caminho feita pela pálpebra de baixo


def passo(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def cores(me, img):
    W, H = img.size; px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
    uv = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
    vi = np.zeros(len(me.loops), dtype=np.int64); me.loops.foreach_get('vertex_index', vi)
    c = np.zeros((len(me.vertices), 3)); c[vi] = px[np.clip((uv[:, 1] * H).astype(int), 0, H - 1), np.clip((uv[:, 0] * W).astype(int), 0, W - 1), :3]
    return c, px


def esfera(q):
    A = np.c_[2 * q, np.ones(len(q))]; bb = (q ** 2).sum(1); c, *_ = np.linalg.lstsq(A, bb, rcond=None)
    cen = c[:3]; return cen, float(np.sqrt(c[3] + (cen ** 2).sum()))


def repintar_borda(me, img, ids, P):
    W, H = img.size; px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
    uv = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
    from mathutils.geometry import barycentric_transform
    n = 0
    for f in me.polygons:
        if f.material_index != 0 or not any(v in ids for v in f.vertices): continue
        t = uv[list(f.loop_indices)] * [W, H]
        x0, y0 = np.floor(t.min(0)).astype(int); x1, y1 = np.ceil(t.max(0)).astype(int)
        x0, y0 = max(0, x0), max(0, y0); x1, y1 = min(W - 1, x1), min(H - 1, y1)
        if x1 <= x0 or y1 <= y0: continue
        X, Y = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        A, B, C = t[0], t[1], t[2]
        d = (B[1] - C[1]) * (A[0] - C[0]) + (C[0] - B[0]) * (A[1] - C[1])
        if abs(d) < 1e-9: continue
        l1 = ((B[1] - C[1]) * (X - C[0]) + (C[0] - B[0]) * (Y - C[1])) / d
        l2 = ((C[1] - A[1]) * (X - C[0]) + (A[0] - C[0]) * (Y - C[1])) / d
        m = (l1 >= 0) & (l2 >= 0) & (1 - l1 - l2 >= 0)
        blk = px[y0:y1 + 1, x0:x1 + 1]
        L = blk[..., :3].mean(2)
        pele = m & (blk[..., 1] > blk[..., 0] * 0.45) & (L > 0.35)
        ruim = m & ~pele
        if ruim.any() and pele.sum() > 3:
            blk[ruim, :3] = np.median(blk[pele][:, :3], 0); n += int(ruim.sum())
            px[y0:y1 + 1, x0:x1 + 1] = blk
    img.pixels.foreach_set(px.ravel()); img.update(); img.save()
    return n


def fazer():
    ob = bpy.data.objects['Digo_cabeca']; me = ob.data
    img = bpy.data.images['digo_cabeca_cor']
    cor, px = cores(me, img)
    P = np.array([v.co[:] for v in me.vertices])
    lum = cor.mean(1); sat = cor.max(1) - cor.min(1)
    pele = (cor[:, 1] > cor[:, 0] * 0.42) & (cor[:, 0] > cor[:, 2] * 1.25) & (lum > 0.30)
    olhos = []
    for s, nome in ((1, 'L'), (-1, 'R')):   # L = esquerdo do personagem (x > 0 no Blender)
        zona = (np.sign(P[:, 0]) == s) & (np.abs(np.abs(P[:, 0]) - 0.050) < 0.035) & (np.abs(P[:, 2] - 1.348) < 0.035) & (P[:, 1] < -0.03)
        branco = zona & (lum > 0.70) & (sat < 0.15)
        cen, r = esfera(P[branco])
        d = np.linalg.norm(P - cen, axis=1)
        # carúncula (o rosado do canto de dentro) é pele: fica (sem ela o globo aparecia no canto, aberto e fechado)
        q_ = P - cen; az_ = np.degrees(np.arctan2(q_[:, 0] * s, -q_[:, 1]))
        rosa = (cor[:, 0] > 0.45) & (cor[:, 1] > cor[:, 0] * 0.22) & (cor[:, 1] < cor[:, 0] * 0.62) & (cor[:, 2] < cor[:, 0] * 0.62) & (az_ < -25)
        calota = zona & (np.abs(d - r) < 0.0030) & ~pele & ~rosa
        olhos.append(dict(s=s, nome=nome, cen=Vector(cen), r=r, calota=calota))
    # ---- 1) tira a calota (abertura), guardando a geometria dela com UV para o globo
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
    uvl = bm.loops.layers.uv.active
    res = {}
    for o in olhos:
        fs = [f for f in bm.faces if sum(o['calota'][v.index] for v in f.verts) * 3 >= 2 * len(f.verts)]
        # calota guardada (cópia) para transferir o UV
        cb = bmesh.new(); mp = {}
        cu = cb.loops.layers.uv.new('UV')
        for f in fs:
            vs = []
            for v in f.verts:
                if v.index not in mp: mp[v.index] = cb.verts.new(v.co)
                vs.append(mp[v.index])
            try:
                nf = cb.faces.new(vs)
                for l, l0 in zip(nf.loops, f.loops): l[cu].uv = l0[uvl].uv
            except ValueError: pass
        cb.verts.ensure_lookup_table(); cb.faces.ensure_lookup_table()
        o['calota_bm'] = cb; o['n_faces'] = len(fs)
        # UV de um ponto de branco puro (para a parte de trás do globo)
        melhor, uvb = -1, None
        for f in fs:
            for l in f.loops:
                u, w = l[uvl].uv; c = px[min(img.size[1] - 1, int(w * img.size[1])), min(img.size[0] - 1, int(u * img.size[0])), :3]
                sc = c.mean() - (c.max() - c.min())
                if sc > melhor: melhor, uvb = sc, l[uvl].uv.copy()
        o['uv_branco'] = uvb
        bmesh.ops.delete(bm, geom=fs, context='FACES_ONLY')
        # lasquinhas da calota que sobraram dentro da abertura: faces rentes à esfera do olho
        cen_, r_ = o['cen'], o['r']
        resto = [f for f in bm.faces if (f.calc_center_median() - cen_).length < r_ + 0.0016 and f.calc_center_median().y < cen_.y]
        bmesh.ops.delete(bm, geom=resto, context='FACES_ONLY')
        o['n_resto'] = len(resto)
    soltos = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=soltos, context='VERTS')
    # borda da abertura lisa e arredondada (30/10: serrilhada, "pontuda"):
    #  a) a borda segue a média das vizinhas ao longo do laço, sem sair da casca (mesma distância do centro do olho);
    #  b) ganha espessura: uma volta nova 1,4 mm para dentro (para o globo), como a borda redonda da pálpebra do Meshy
    for o in olhos:
        cen, r = o['cen'], o['r']
        def na_borda(e): return e.is_boundary and all((v.co - cen).length < r * 1.6 and v.co.y - cen.y < r * 0.2 for v in e.verts)
        ed = [e for e in bm.edges if na_borda(e)]
        vs = {v for e in ed for v in e.verts}
        for _ in range(12):
            novo = {}
            for v in vs:
                viz = [e.other_vert(v) for e in v.link_edges if e in ed]
                if len(viz) != 2: continue
                m = (viz[0].co + viz[1].co) * 0.5
                p = v.co * 0.5 + m * 0.5
                d0 = (v.co - cen).length
                novo[v] = cen + (p - cen).normalized() * d0
            for v, p in novo.items(): v.co = p
        # um anel de dentro da pele também, de leve (a curva não fica com quina logo atrás da borda)
        anel = {e.other_vert(v) for v in vs for e in v.link_edges} - vs
        for _ in range(4):
            for v in anel:
                viz = [e.other_vert(v) for e in v.link_edges]
                m = sum((x.co for x in viz), Vector()) / len(viz); d0 = (v.co - cen).length
                v.co = cen + (v.co * 0.6 + m * 0.4 - cen).normalized() * d0
        ext = bmesh.ops.extrude_edge_only(bm, edges=ed)
        novos_v = [x for x in ext['geom'] if isinstance(x, bmesh.types.BMVert)]
        for v in novos_v:
            dirc = (cen - v.co).normalized()
            p = v.co + dirc * 0.0014
            dd = (p - cen).length
            v.co = cen + (p - cen) * (max(dd, r + 0.0006) / dd)   # nunca encosta no globo
        for f in [x for x in ext['geom'] if isinstance(x, bmesh.types.BMFace)]:
            f.smooth = True; f.material_index = 1   # pele lisa (o UV da borda puxava o branco do olho pintado)
    # etiqueta por vértice (0 = pele, 1 = globo L, 2 = globo R): o BMesh reaproveita vagas de vértices apagados,
    # então a ordem não diz quem é globo
    etq = bm.verts.layers.int.new('globo')
    # ---- 2) globos (esferas com o polo para a frente), UV vindo da calota
    for o in olhos:
        cen, r = o['cen'], o['r'] * 0.992
        cb = o['calota_bm']; arv = BVHTree.FromBMesh(cb)
        cu = cb.loops.layers.uv.active
        # ângulo da calota (até onde o olho pintado vai, visto do centro)
        cq = np.array([v.co[:] for v in cb.verts])
        fr = Vector((0, -1, 0))
        ang_cal = max(math.acos(max(-1, min(1, (Vector(p) - cen).normalized().dot(fr)))) for p in cq)
        gb = bmesh.ops.create_uvsphere(bm, u_segments=40, v_segments=28, radius=r, matrix=Matrix.Translation(cen) @ Matrix.Rotation(math.radians(90), 4, 'X'))
        verts_g = gb['verts']
        o['globo'] = {v for v in verts_g}
        for v in verts_g: v[etq] = 1 if o['nome'] == 'L' else 2
        faces_g = {f for v in verts_g for f in v.link_faces}
        for f in faces_g:
            f.smooth = True; f.material_index = 2 if o['nome'] == 'L' else 3
            for l in f.loops:
                q = (l.vert.co - cen) / r
                if q.y < 0: l[uvl].uv = Vector((0.5 + 0.5 * q.x, 0.5 + 0.5 * q.z))   # frente: projeção plana
                else: l[uvl].uv = Vector((0.5 + 0.5 * q.x, 0.5 + 0.5 * q.z)) if abs(q.x) > 0.98 or abs(q.z) > 0.98 else Vector((0.03, 0.5))   # trás: esclera
        # textura do globo desenhada (como os olhos do Genies): esclera, íris castanha em degradê com anel escuro e fios,
        # pupila preta e brilho. Coordenadas = projeção de frente do globo (raio 1 = borda da esfera).
        N = 512
        u = (np.arange(N) + 0.5) / N * 2 - 1
        X, Z = np.meshgrid(u, u)
        rho = np.sqrt(X * X + Z * Z)
        ang = np.arctan2(Z, X)
        tex = np.ones((N, N, 4), np.float32)
        esc = np.array([0.95, 0.93, 0.91])
        tex[..., :3] = esc - 0.10 * np.clip((rho - 0.55) / 0.45, 0, 1)[..., None]          # esclera sombreada na borda
        R_IRIS, R_PUP = 0.43, 0.19
        t = np.clip((rho - R_PUP) / (R_IRIS - R_PUP), 0, 1)
        fios = 0.06 * np.sin(ang * 46) * np.sin(ang * 13 + 1.3)                             # fios da íris
        iris = np.stack([0.47 - 0.20 * t, 0.24 - 0.11 * t, 0.10 - 0.05 * t], -1) * (1 + fios)[..., None]
        anel = np.clip((rho - (R_IRIS - 0.045)) / 0.045, 0, 1)[..., None]
        iris = iris * (1 - anel) + np.array([0.10, 0.05, 0.03]) * anel
        m_ir = rho < R_IRIS
        tex[m_ir, :3] = iris[m_ir]
        borda = (rho >= R_IRIS) & (rho < R_IRIS + 0.012)                                    # borda suave para a esclera
        tex[borda, :3] = 0.5 * tex[borda, :3] + 0.5 * np.array([0.10, 0.05, 0.03])
        m_pu = rho < R_PUP
        tex[m_pu, :3] = np.array([0.02, 0.015, 0.015])
        # brilho (em cima, para fora do rosto) e um menor embaixo
        lado_b = 1.0 if o['nome'] == 'L' else -1.0
        for (bx, bz, br, k) in ((0.14 * lado_b, 0.17, 0.075, 1.0), (-0.10 * lado_b, -0.12, 0.035, 0.7)):
            d = np.sqrt((X - bx) ** 2 + (Z - bz) ** 2)
            w = np.clip(1 - (d / br) ** 2, 0, 1)[..., None] * k
            tex[..., :3] = tex[..., :3] * (1 - w) + w
        nome_img = 'digo_olho_' + o['nome']
        im = bpy.data.images.get(nome_img) or bpy.data.images.new(nome_img, N, N)
        im.pixels.foreach_set(tex.ravel()); im.update()
        im.filepath_raw = r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/tex/" + nome_img + ".png"; im.file_format = 'PNG'; im.save()
        o['img'] = im
    bmesh.ops.recalc_face_normals(bm, faces=[f for o in olhos for f in {f for v in o['globo'] for f in v.link_faces}])
    me2 = bpy.data.meshes.new('Digo_cabeca'); bm.to_mesh(me2)
    bm.free()
    at = me2.attributes['globo']; eg = np.zeros(len(me2.vertices), np.int32); at.data.foreach_get('value', eg)
    idx_globo = {'L': np.where(eg == 1)[0].tolist(), 'R': np.where(eg == 2)[0].tolist()}
    pele_ids = np.where(eg == 0)[0]
    for o in olhos: o['calota_bm'].free()
    # troca a malha mantendo materiais, grupos e pesos (vértices da pele mantêm o índice? não: refaz pesos por posição)
    pesos_antes = {}
    Pv = np.array([v.co[:] for v in me.vertices])
    from mathutils.kdtree import KDTree
    kd = KDTree(len(Pv))
    for i, p in enumerate(Pv): kd.insert(p, i)
    kd.balance()
    grupos = [g.name for g in ob.vertex_groups]
    W0 = [[(ob.vertex_groups[g.group].name, g.weight) for g in v.groups] for v in me.vertices]
    for m in me.materials: me2.materials.append(m)
    while len(me2.materials) < 2: me2.materials.append(me.materials[0])
    for o in olhos:
        mt = bpy.data.materials.get('Digo_olho_' + o['nome']) or bpy.data.materials.new('Digo_olho_' + o['nome'])
        mt.use_nodes = True; nt = mt.node_tree
        bs = nt.nodes['Principled BSDF']; bs.inputs['Roughness'].default_value = 0.12
        tx = [n for n in nt.nodes if n.type == 'TEX_IMAGE']
        tx = tx[0] if tx else nt.nodes.new('ShaderNodeTexImage')
        tx.image = o['img']; nt.links.new(tx.outputs['Color'], bs.inputs['Base Color'])
        me2.materials.append(mt)
    ob.data = me2
    for g in list(ob.vertex_groups): ob.vertex_groups.remove(g)
    G = {n: ob.vertex_groups.new(name=n) for n in grupos}
    globo_set = set(idx_globo['L']) | set(idx_globo['R'])
    for v in me2.vertices:
        if v.index in globo_set:
            G['FaceBind'].add([v.index], 1.0, 'REPLACE'); continue
        _, j, _ = kd.find(v.co)
        for n, w in W0[j]: G[n].add([v.index], w, 'REPLACE')
    me2.shade_smooth() if hasattr(me2, 'shade_smooth') else None
    # ---- 3) formas
    P2 = np.array([v.co[:] for v in me2.vertices])
    ob.shape_key_add(name='Basis', from_mix=False)
    def nova(nome, desloc):
        k = ob.shape_key_add(name=nome, from_mix=False)
        k.data.foreach_set('co', (P2 + desloc).ravel()); k.value = 0.0
    def girar(ids, cen, eixo, ang, w=None):
        D = np.zeros_like(P2)
        c = np.array(cen[:])
        for n, i in enumerate(ids):
            a = ang * (w[n] if w is not None else 1.0)
            R = np.array(Matrix.Rotation(a, 3, eixo))
            D[i] = R @ (P2[i] - c) + c - P2[i]
        return D
    rel = {}
    for o in olhos:
        cen = o['cen']; ids = idx_globo[o['nome']]; lado = o['nome']
        # olhar: o globo gira (esquerda = para +x do personagem)
        nova('EYES_LOOK_LEFT_' + lado, girar(ids, cen, Vector((0, 0, 1)), ANG_LADO))
        nova('EYES_LOOK_RIGHT_' + lado, girar(ids, cen, Vector((0, 0, 1)), -ANG_LADO))
        nova('EYES_LOOK_UP_' + lado, girar(ids, cen, Vector((1, 0, 0)), -ANG_CIMA))
        nova('EYES_LOOK_DOWN_' + lado, girar(ids, cen, Vector((1, 0, 0)), ANG_BAIXO))
        # piscar: borda da abertura (vértices da pele que eram vizinhos da calota) -> elevação por coluna
        c = np.array(cen[:])
        Q = np.zeros_like(P2) + 1e3; Q[pele_ids] = P2[pele_ids] - c   # globos ficam longe (fora de qualquer seleção)
        dist = np.linalg.norm(Q, axis=1)
        elev = np.arctan2(Q[:, 2], -Q[:, 1])                 # para cima = +
        azim = np.arctan2(Q[:, 0], -Q[:, 1])
        # borda = vértices da pele a < 2,5 mm da esfera e perto da abertura (frente)
        borda = np.zeros(len(P2), bool)
        bmb = bmesh.new(); bmb.from_mesh(me2); bmb.verts.ensure_lookup_table()
        import unir as UN
        lac = [l for l, f in UN.lacos(bmb, lambda e: all(eg[v.index] == 0 and (v.co - cen).length < o['r'] * 1.6 and (v.co.y - cen.y) < 0 for v in e.verts))]
        if lac:
            for v in max(lac, key=len): borda[v.index] = True     # só o laço da abertura (pedaços soltos de borda ficam fora)
        bmb.free()
        # pálpebra de cima e de baixo: a borda em cada coluna (azimute) dá a elevação de cima e de baixo
        nb = 32; bins = np.linspace(-math.radians(80), math.radians(80), nb + 1)
        eu = np.full(nb, np.nan); el = np.full(nb, np.nan)
        # borda de cada pálpebra por coluna: a pele mais baixa acima do centro do olho (pálpebra de cima) e a mais alta
        # abaixo (de baixo) — a abertura é vazia, então são exatamente as bordas
        perto = (dist < o['r'] * 1.5) & (Q[:, 1] < -o['r'] * 0.08)   # até os cantos (a abertura dá a volta no globo)
        bmb = bmesh.new(); bmb.from_mesh(me2); bmb.verts.ensure_lookup_table()
        bord = np.zeros(len(P2), bool)
        for e in bmb.edges:
            if e.is_boundary and all(eg[v.index] == 0 and (v.co - cen).length < o['r'] * 1.6 and (v.co.y - cen.y) < o['r'] * 0.2 for v in e.verts):
                for v in e.verts: bord[v.index] = True
        bmb.free()
        meio = np.median(elev[bord]) if bord.any() else 0.0
        for k in range(nb):
            mb = bord & (azim >= bins[k]) & (azim < bins[k + 1])
            m = perto & (azim >= bins[k]) & (azim < bins[k + 1])
            up, lo = mb & (elev >= meio), mb & (elev < meio)
            if up.any() and lo.any():
                eu[k] = elev[up].min(); el[k] = elev[lo].max()          # borda de verdade
            else:
                if (m & (elev > meio)).sum() >= 1: eu[k] = elev[m & (elev > meio)].min()
                if (m & (elev < meio)).sum() >= 1: el[k] = elev[m & (elev < meio)].max()
        ok_ = ~np.isnan(eu) & ~np.isnan(el)
        eu[~ok_] = np.nan; el[~ok_] = np.nan
        ok = ~np.isnan(eu)
        cx = (bins[:-1] + bins[1:]) / 2
        # perfil das pálpebras alisado ao longo do olho (mediana de 3 + média): nenhuma coluna escapa das vizinhas
        for arr in (eu, el):
            v_ = np.interp(cx, cx[ok], arr[ok])
            m3 = np.array([np.median(v_[max(0, k - 1):k + 2]) for k in range(len(v_))])
            arr[:] = np.convolve(np.r_[m3[0], m3, m3[-1]], [0.25, 0.5, 0.25], 'valid')
        ok = np.ones(len(eu), bool)
        if False: print('perfil', lado, 'cima', np.degrees(eu).round(0).tolist(), 'baixo', np.degrees(el).round(0).tolist())
        eu_f = lambda a: np.interp(a, cx[ok], eu[ok]); el_f = lambda a: np.interp(a, cx[ok], el[ok])
        regiao = (dist < o['r'] * 1.75) & (np.abs(azim) < math.radians(88)) & (Q[:, 1] < o['r'] * 0.2)
        ids_p = np.where(regiao)[0]
        e_u = eu_f(azim[ids_p]); e_l = el_f(azim[ids_p]); e_m = e_l + BAIXO_SOBE * (e_u - e_l)
        cima = elev[ids_p] >= (e_u + e_l) / 2
        # quanto cada vértice gira (fecha): 1 na borda, sumindo até 2,2 raios e até a sobrancelha
        fall = 1 - passo(o['r'] * 1.04, o['r'] * 1.6, dist[ids_p])
        # e some acima da borda de cima / abaixo da de baixo (a sobrancelha e a bochecha ficam paradas)
        fall *= np.where(cima, 1 - passo(e_u + math.radians(8), e_u + math.radians(30), elev[ids_p]),
                         1 - passo(-(e_l - math.radians(8)), -(e_l - math.radians(28)), -elev[ids_p]))
        canto = 1 + 0.45 * passo(math.radians(35), math.radians(70), np.abs(azim[ids_p]))   # cantos fecham mais (sem entalhe)
        alvo = np.where(cima, (e_u - e_m) * 1.16 * canto, -(e_m - e_l) * 1.05 * canto)   # a de cima passa um pouco: fecha sem fresta      # giro em X positivo abaixa: a de cima desce, a de baixo sobe
        # cada vértice gira em volta do eixo lateral que passa no centro do olho
        # fechado = giro puro; e um quadro do meio (metade do giro) para a piscada seguir o arco do olho
        # (no Unity vira quadro intermediário da mesma forma, peso 50)
        D = np.zeros_like(P2); D50 = np.zeros_like(P2)
        for n, i in enumerate(ids_p):
            a = alvo[n] * fall[n]
            if abs(a) < 1e-5: continue
            for DD, aa in ((D, a), (D50, a / 2)):
                R = np.array(Matrix.Rotation(aa, 3, Vector((1, 0, 0))))
                DD[i] = R @ (P2[i] - c) + c - P2[i]
        # no fechado o globo recua (encolhe 35 % para o centro): nenhum branco aparece em fresta de canto
        gi = np.array(ids)
        D[gi] = (P2[gi] - c) * -0.35; D50[gi] = (P2[gi] - c) * -0.12
        nova('EYES_CLOSED_' + lado + '__50', D50)
        nova('EYES_CLOSED_' + lado, D)
        # restos da íris pintada na pálpebra de baixo: pixels escuros dos triângulos da borda de baixo viram a pele em volta
        baixo_ids = set(np.where(borda & (elev < (eu_f(azim) + el_f(azim)) / 2))[0].tolist())
        repintar_borda(me2, img, baixo_ids, P2)
        rel[lado] = dict(centro=[round(x, 4) for x in cen], raio=round(o['r'], 4), faces_calota=o['n_faces'], lascas=o['n_resto'], borda=int(borda.sum()),
                         colunas_borda=int(ok.sum()), palpebra_verts=int(len(ids_p)))
    return rel
