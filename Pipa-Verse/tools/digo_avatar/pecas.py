# Passo F (20/10/2026): roupas e cabelo do Digo como peças separadas (igual às roupas do Genies).
# Cada peça: região do Digo atual -> malha própria (soldada, sem fiapos) -> densidade de jogo -> UV próprio ->
# cor e normal assadas da malha de 424 mil vértices -> espessura de tecido -> pesos copiados do corpo.
import bpy, bmesh, numpy as np, os, time
from mathutils import Vector
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/"
TEX = D + "texturas/"
rig = bpy.data.objects['Digo_novo_rig']; rig.data.pose_position = 'REST'
src = bpy.data.objects['Digo_novo_malha']
L = np.load(D + "dados/rotulos.npy")
me_s = src.data
co = np.empty(len(me_s.vertices) * 3, np.float32); me_s.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
vi = np.empty(len(me_s.loops), np.int64); me_s.loops.foreach_get('vertex_index', vi); tri = vi.reshape(-1, 3)
col = bpy.data.collections['Digo_avatar']

# nome, rótulo, lado (0 = os dois), alvo de vértices, espessura (m), folga na borda (m), resolução da textura
PECAS = [('P_camiseta', 2, 0, 9000, 0.0035, 0.003, 2048), ('P_bermuda', 3, 0, 7000, 0.0035, 0.003, 2048),
         ('P_meiaE', 4, 1, 1500, 0.0015, 0.0015, 1024), ('P_meiaD', 4, -1, 1500, 0.0015, 0.0015, 1024),
         ('P_tenisE', 5, 1, 6000, 0.0, 0.0, 2048), ('P_tenisD', 5, -1, 6000, 0.0, 0.0, 2048),
         ('P_cabelo', 1, 0, 16000, 0.004, 0.0, 2048), ('P_sobrancelha', 7, 0, 1600, 0.0015, 0.0, 512)]
import sys
SO = sys.argv[-1] if False else None


def extrair(nome, rot, lado):
    lt = L[tri]
    m = (lt == rot).all(1)
    if lado: m &= np.sign(co[tri].mean(1)[:, 0]) == lado
    f = tri[m]; usados = np.unique(f); mapa = -np.ones(len(co), np.int64); mapa[usados] = np.arange(len(usados))
    me = bpy.data.meshes.new(nome); me.from_pydata(co[usados].tolist(), [], mapa[f].tolist()); me.update()
    ob = bpy.data.objects.get(nome)
    if ob: bpy.data.objects.remove(ob, do_unlink=True)
    ob = bpy.data.objects.new(nome, me); col.objects.link(ob)
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=2e-5)
    # tira ilhas pequenas (fiapos de rótulo)
    ilhas = []; vist = set()
    for fc in bm.faces:
        if fc.index in vist: continue
        pilha = [fc]; comp = []
        while pilha:
            x = pilha.pop()
            if x.index in vist: continue
            vist.add(x.index); comp.append(x)
            for e in x.edges:
                for y in e.link_faces:
                    if y.index not in vist: pilha.append(y)
        ilhas.append(comp)
    maior = max(len(c) for c in ilhas)
    lixo = [fc for c in ilhas if len(c) < maior * (0.02 if rot != 1 else 0.004) for fc in c]
    bmesh.ops.delete(bm, geom=lixo, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    # fecha buracos pequenos (perímetro < 12 cm); aberturas de gola/manga/barra ficam
    bm.edges.ensure_lookup_table()
    bordas = [e for e in bm.edges if e.is_boundary]; vist = set(); fechar = []
    for e0 in bordas:
        if e0.index in vist: continue
        laco = []; pilha = [e0]
        while pilha:
            e = pilha.pop()
            if e.index in vist: continue
            vist.add(e.index); laco.append(e)
            for v in e.verts:
                for e2 in v.link_edges:
                    if e2.is_boundary and e2.index not in vist: pilha.append(e2)
        if sum(e.calc_length() for e in laco) < 0.12: fechar += laco
    if fechar: bmesh.ops.holes_fill(bm, edges=fechar, sides=0)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    # alisa as bordas abertas (gola/manga/barra sem serrilhado)
    for _ in range(20):
        novo = {}
        for v in bm.verts:
            if not v.is_boundary: continue
            viz = [e.other_vert(v) for e in v.link_edges if e.is_boundary]
            if len(viz) == 2: novo[v] = (v.co * 0.5 + (viz[0].co + viz[1].co) * 0.25)
        for v, c in novo.items(): v.co = c
    bm.to_mesh(me); bm.free(); me.update()
    return ob


def ativo(ob):
    for o in bpy.context.view_layer.objects: o.select_set(False)
    ob.hide_set(False); ob.select_set(True); bpy.context.view_layer.objects.active = ob


def reduzir(ob, alvo):
    n = len(ob.data.vertices)
    if n > alvo:
        md = ob.modifiers.new('red', 'DECIMATE'); md.ratio = alvo / n; md.use_collapse_triangulate = True
        ativo(ob); bpy.ops.object.modifier_apply(modifier=md.name)
    bm = bmesh.new(); bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=2e-4)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_area() < 1e-9], context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bm.to_mesh(ob.data); bm.free()
    for p in ob.data.polygons: p.use_smooth = True


def uv(ob):
    ativo(ob); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.004)
    bpy.ops.object.mode_set(mode='OBJECT')


def assar(ob, nome, res):
    m = bpy.data.materials.get('M_' + nome) or bpy.data.materials.new('M_' + nome); m.use_nodes = True
    ob.data.materials.clear(); ob.data.materials.append(m)
    nt = m.node_tree; nt.nodes.clear()
    o = nt.nodes.new('ShaderNodeOutputMaterial'); b = nt.nodes.new('ShaderNodeBsdfPrincipled'); nt.links.new(b.outputs[0], o.inputs[0])
    ims = {}
    for tipo, dado in (('cor', False), ('normal', True)):
        im = bpy.data.images.get(nome + '_' + tipo)
        if im: bpy.data.images.remove(im)
        im = bpy.data.images.new(nome + '_' + tipo, res, res, alpha=False, is_data=dado); ims[tipo] = im
    alvo = nt.nodes.new('ShaderNodeTexImage'); alvo.name = 'ALVO'
    cena = bpy.context.scene; cena.render.engine = 'CYCLES'
    cena.render.bake.use_selected_to_active = True; cena.render.bake.cage_extrusion = 0.008; cena.render.bake.max_ray_distance = 0.02
    cena.render.bake.margin = 6
    for tipo, bt, filt in (('cor', 'DIFFUSE', {'COLOR'}), ('normal', 'NORMAL', None)):
        alvo.image = ims[tipo]; nt.nodes.active = alvo
        for x in bpy.context.view_layer.objects: x.select_set(False)
        src.hide_set(False); ob.hide_set(False); src.select_set(True); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        kw = {'type': bt}
        if filt: kw['pass_filter'] = filt
        bpy.ops.object.bake(**kw)
        ims[tipo].filepath_raw = TEX + ims[tipo].name + '.png'; ims[tipo].file_format = 'PNG'; ims[tipo].save()
    nt.nodes.remove(alvo)
    if nome in ('P_camiseta', 'P_bermuda', 'P_meiaE', 'P_meiaD'):
        # manchas cor de pele dentro do tecido (sobras de rótulo) viram o tecido em volta
        im = ims['cor']; a = np.empty(res * res * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(res, res, 4)
        c = a[..., :3]; V = c.max(-1); S = (c.max(-1) - c.min(-1)) / np.maximum(V, 1e-4)
        r_, g_, b_ = c[..., 0], c[..., 1], c[..., 2]
        pele = (r_ > g_) & (g_ > b_) & (g_ > r_ * 0.6) & (S > 0.2) & (S < 0.7) & (V > 0.7)
        if nome.startswith('P_meia'): pele &= ~((S < 0.25) & (V > 0.7))
        ok = (V > 0.02) & ~pele
        med = np.median(c[ok], axis=0) if nome != 'P_bermuda' else None
        for _ in range(40):
            if not pele.any(): break
            s_ = np.zeros_like(c); q = np.zeros(pele.shape, np.float32)
            for dy, dx in ((0, 2), (0, -2), (2, 0), (-2, 0)):
                s_ += np.roll(c * ok[..., None], (dy, dx), (0, 1)); q += np.roll(ok.astype(np.float32), (dy, dx), (0, 1))
            m = pele & (q > 0); c[m] = s_[m] / q[m][:, None]; ok |= m; pele &= ~m
        if med is not None and pele.any(): c[pele] = med
        a[..., :3] = c; im.pixels.foreach_set(a.ravel()); im.update(); im.save()
    tc = nt.nodes.new('ShaderNodeTexImage'); tc.image = ims['cor']; nt.links.new(tc.outputs[0], b.inputs['Base Color'])
    tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = ims['normal']; tn.image.colorspace_settings.name = 'Non-Color'
    nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(tn.outputs[0], nm.inputs['Color']); nt.links.new(nm.outputs[0], b.inputs['Normal'])
    b.inputs['Roughness'].default_value = 0.85 if 'cabelo' not in nome else 0.45
    b.inputs['Sheen Weight'].default_value = 0.3 if nome in ('P_camiseta', 'P_bermuda', 'P_meiaE', 'P_meiaD') else 0.0


def folga_borda(ob, folga):
    if folga <= 0: return
    bm = bmesh.new(); bm.from_mesh(ob.data); bm.normal_update()
    borda = [v for v in bm.verts if v.is_boundary]
    if not borda: bm.free(); return
    from mathutils.kdtree import KDTree
    kd = KDTree(len(borda))
    for i, v in enumerate(borda): kd.insert(v.co, i)
    kd.balance()
    for v in bm.verts:
        _, _, d = kd.find(v.co)
        f = max(0.0, 1 - d / 0.025)
        v.co += v.normal * folga * f * f
    bm.to_mesh(ob.data); bm.free()


def espessura(ob, t):
    if t <= 0: return
    md = ob.modifiers.new('esp', 'SOLIDIFY'); md.thickness = t; md.offset = -1; md.use_rim = True; md.use_even_offset = False; md.use_quality_normals = True; md.thickness_clamp = 1.0
    ativo(ob); bpy.ops.object.modifier_apply(modifier=md.name)


def pesos(ob, nome):
    ob.vertex_groups.clear()
    fontes = [bpy.data.objects['D_corpo']] + ([bpy.data.objects['D_rosto']] if nome in ('P_cabelo', 'P_sobrancelha', 'P_camiseta') else [])
    if nome in ('P_cabelo', 'P_sobrancelha'):
        vg = ob.vertex_groups.new(name='Head'); vg.add(list(range(len(ob.data.vertices))), 1.0, 'REPLACE')
    else:
        for fo in fontes:
            for g in fo.vertex_groups:
                if g.name not in ob.vertex_groups: ob.vertex_groups.new(name=g.name)
        # cópia por vizinhança de superfície (pele mais próxima), depois alisada
        from mathutils.bvhtree import BVHTree
        dados = []
        for fo in fontes:
            me = fo.data; P = [fo.matrix_world @ v.co for v in me.vertices]
            bv = BVHTree.FromPolygons(P, [tuple(p.vertices) for p in me.polygons])
            nomes = [g.name for g in fo.vertex_groups]
            W = np.zeros((len(me.vertices), len(nomes)))
            for v in me.vertices:
                for g in v.groups: W[v.index, g.group] = g.weight
            dados.append((bv, me, nomes, W))
        cols = {g.name: i for i, g in enumerate(ob.vertex_groups)}
        Wo = np.zeros((len(ob.data.vertices), len(cols)))
        for v in ob.data.vertices:
            melhor = None
            for bv, me, nomes, W in dados:
                loc, nor, fi, dist = bv.find_nearest(ob.matrix_world @ v.co)
                if loc is not None and (melhor is None or dist < melhor[0]): melhor = (dist, loc, fi, me, nomes, W)
            _, loc, fi, me, nomes, W = melhor
            pv = me.polygons[fi].vertices
            a, b_, c = (me.vertices[i].co for i in pv)
            from mathutils.geometry import barycentric_transform
            # pesos baricêntricos no triângulo achado
            tri_ = [Vector(a), Vector(b_), Vector(c)]
            ar = lambda p, q, r: ((q - p).cross(r - p)).length
            tot = ar(*tri_) or 1e-12
            bw = [ar(loc, tri_[1], tri_[2]) / tot, ar(tri_[0], loc, tri_[2]) / tot, ar(tri_[0], tri_[1], loc) / tot]
            for k, i in enumerate(pv):
                for j, n in enumerate(nomes):
                    if W[i, j]: Wo[v.index, cols[n]] += bw[k] * W[i, j]
        # alisar ao longo da peça (roupa folgada não deve dobrar em degrau)
        ed = np.array([e.vertices for e in ob.data.edges])
        for _ in range(6):
            s = np.zeros_like(Wo); c_ = np.zeros(len(Wo))
            np.add.at(s, ed[:, 0], Wo[ed[:, 1]]); np.add.at(s, ed[:, 1], Wo[ed[:, 0]])
            np.add.at(c_, ed[:, 0], 1); np.add.at(c_, ed[:, 1], 1)
            Wo = 0.5 * Wo + 0.5 * s / np.maximum(c_, 1)[:, None]
        Wo /= np.maximum(Wo.sum(1), 1e-9)[:, None]
        for n, j in cols.items():
            g = ob.vertex_groups[n]
            for i in np.nonzero(Wo[:, j] > 0.005)[0]: g.add([int(i)], float(Wo[i, j]), 'REPLACE')
    ob.parent = rig; ob.matrix_parent_inverse = rig.matrix_world.inverted()
    md = ob.modifiers.new('Esqueleto', 'ARMATURE'); md.object = rig


lista = PECAS
filtro = bpy.app.driver_namespace.get('pecas_filtro')
if filtro: lista = [p for p in PECAS if p[0] in filtro]
for nome, rot, lado, alvo, esp, folga, res in lista:
    t = time.time()
    ob = extrair(nome, rot, lado); n0 = len(ob.data.vertices)
    reduzir(ob, alvo); uv(ob); assar(ob, nome, res)
    folga_borda(ob, folga); espessura(ob, esp); pesos(ob, nome)
    print(nome, 'vértices', n0, '->', len(ob.data.vertices), round(time.time() - t, 1), 's')
src.hide_set(True)
print('fim')
