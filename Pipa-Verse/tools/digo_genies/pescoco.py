# 29/10/2026 — cabeça do Digo (Meshy) no corpo Genies com PESCOÇO CONTÍNUO (o Eduardo reprovou a 1ª junta: degrau, fresta,
# gola vermelha pendurada, "pior que o Frankenstein").
#  1. cabeça do Meshy: solda as costuras, reduz, e corta num PLANO (z 1,214) onde a pele dá a volta inteira (abaixo disso é gola);
#  2. pescoço do Genies cortado num plano (z 1,162): sobra a base dele, ligada ao corpo como no Genies;
#  3. pescoço novo modelado entre os dois anéis: ponte + anéis intermediários em curva (Hermite) que seguem a direção das
#     duas superfícies — sem degrau; a ponta de baixo usa os MESMOS vértices do anel do Genies (soldados), a de cima os da cabeça;
#  4. tudo vira um objeto só (Digo_cabeca): cabeça + pescoço novo + base do pescoço do Genies; pesos do Genies embaixo,
#     cabeça (FaceBind) em cima, misturados ao longo do pescoço.
import bpy, bmesh, numpy as np, math
from mathutils import Matrix, Vector
import cabeca_meshy as CM

Z_CABECA = 1.214         # corte da cabeça (no Digo de referência)
Z_GENIES = 1.162         # corte do pescoço do Genies
DESLOC = Vector((0.0, 0.0675, -0.012))   # cabeça do Meshy -> corpo Genies (medido e conferido)
TRIS = 32000
ANEIS = 6


def passo(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a))); return t * t * (3 - 2 * t)


def laco_ordenado(edges):
    """Arestas de borda -> lista de vértices na ordem do laço (o maior laço)."""
    viz = {}
    for e in edges:
        a, b = e.verts
        viz.setdefault(a, []).append(b); viz.setdefault(b, []).append(a)
    vistos, lacos = set(), []
    for v0 in viz:
        if v0 in vistos: continue
        laco = [v0]; vistos.add(v0); ant, cur = None, v0
        while True:
            prox = [n for n in viz[cur] if n is not ant and n not in vistos]
            if not prox: break
            ant, cur = cur, prox[0]; laco.append(cur); vistos.add(cur)
        lacos.append(laco)
    return max(lacos, key=len)


def fazer():
    # ---------- 1) cabeça
    mo = bpy.data.objects['Molde_Digo']; mo.matrix_world = Matrix()
    cor0 = CM.cor_vertices(mo.data)
    camiseta = (cor0[:, 1] < cor0[:, 0] * 0.30) & (cor0[:, 2] < cor0[:, 0] * 0.40) & (cor0[:, 0] > 0.30)
    bm = bmesh.new(); bm.from_mesh(mo.data); bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < Z_CABECA - 0.04 or (camiseta[v.index] and v.co.z < 1.235)], context='VERTS')
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0002)
    me = bpy.data.meshes.new('tmp_cab'); bm.to_mesh(me); bm.free()
    for m in mo.data.materials: me.materials.append(m)
    tmp = bpy.data.objects.new('tmp_cab', me); bpy.context.scene.collection.objects.link(tmp)
    bpy.context.view_layer.objects.active = tmp
    for o in bpy.context.view_layer.objects: o.select_set(False)
    tmp.select_set(True)
    md = tmp.modifiers.new('Reduzir', 'DECIMATE'); md.ratio = min(1.0, TRIS / max(1, sum(len(p.vertices) - 2 for p in me.polygons)))
    bpy.ops.object.modifier_apply(modifier=md.name)
    bm = bmesh.new(); bm.from_mesh(tmp.data)
    r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, Z_CABECA), plane_no=(0, 0, 1), clear_inner=True)
    # só a peça principal (e o cabelo, que fica alto); pedaços baixos soltos saem
    bm.verts.ensure_lookup_table()
    vistos = set(); ilhas = []
    for v in bm.verts:
        if v in vistos: continue
        pilha = [v]; ilha = []; vistos.add(v)
        while pilha:
            a = pilha.pop(); ilha.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b not in vistos: vistos.add(b); pilha.append(b)
        ilhas.append(ilha)
    maior = max(ilhas, key=len)
    lixo = [v for il in ilhas if il is not maior and min(x.co.z for x in il) < Z_CABECA + 0.04 for v in il]
    bmesh.ops.delete(bm, geom=lixo, context='VERTS')
    bmesh.ops.transform(bm, matrix=Matrix.Translation(DESLOC), verts=bm.verts[:])
    uvl = bm.loops.layers.uv.active
    zc = Z_CABECA + DESLOC.z
    borda_c = [e for e in bm.edges if e.is_boundary and all(abs(v.co.z - zc) < 1e-4 for v in e.verts)]
    laco_c = laco_ordenado(borda_c)
    uv_c = {}
    for v in laco_c:
        for l in v.link_loops: uv_c[v] = l[uvl].uv.copy(); break
    # direção da superfície da cabeça descendo, em cada vértice do laço
    dir_c = {}
    for v in laco_c:
        sobe = [e.other_vert(v) for e in v.link_edges if e.other_vert(v).co.z > zc + 1e-4]
        if sobe:
            m = sum((x.co for x in sobe), Vector()) / len(sobe); dir_c[v] = (v.co - m).normalized()
        else: dir_c[v] = Vector((0, 0, -1))
    # ---------- 2) pescoço do Genies (posições do Digo como base, corte no plano)
    g3 = bpy.data.objects['Digo_genies_3_pele']
    Pg = np.array([x.co[:] for x in g3.data.shape_keys.key_blocks['Digo'].data])
    bg = bmesh.new(); bg.from_mesh(g3.data); bg.verts.ensure_lookup_table()
    for v in bg.verts: v.co = Vector(Pg[v.index])
    for lay in list(bg.verts.layers.shape): bg.verts.layers.shape.remove(lay)
    bmesh.ops.bisect_plane(bg, geom=bg.verts[:] + bg.edges[:] + bg.faces[:], plane_co=(0, 0, Z_GENIES), plane_no=(0, 0, 1), clear_outer=True)
    dfg = bg.verts.layers.deform.active
    borda_g = [e for e in bg.edges if e.is_boundary and all(abs(v.co.z - Z_GENIES) < 1e-4 for v in e.verts)]
    laco_g = laco_ordenado(borda_g)
    nomes_g = [x.name for x in g3.vertex_groups]
    # ---------- 3) junta tudo num bmesh: cabeça + base do Genies, e a ponte entre os laços
    out = bmesh.new()
    lay_uv = out.loops.layers.uv.new('UVMap'); lay_df = out.verts.layers.deform.new()
    mat_c, mat_g = 0, 1
    mapa_c = {}
    for v in bm.verts: mapa_c[v] = out.verts.new(v.co)
    uvl_c = bm.loops.layers.uv.active
    for f in bm.faces:
        try:
            nf = out.faces.new([mapa_c[v] for v in f.verts]); nf.material_index = mat_c; nf.smooth = True
            for l, l0 in zip(nf.loops, f.loops): l[lay_uv].uv = l0[uvl_c].uv
        except ValueError: pass
    mapa_g = {}
    uvl_g = bg.loops.layers.uv.active
    for v in bg.verts:
        nv = out.verts.new(v.co); mapa_g[v] = nv
        for gi, w in v[dfg].items(): nv[lay_df][gi] = w
    for f in bg.faces:
        try:
            nf = out.faces.new([mapa_g[v] for v in f.verts]); nf.material_index = mat_g; nf.smooth = True
            for l, l0 in zip(nf.loops, f.loops): l[lay_uv].uv = l0[uvl_g].uv
        except ValueError: pass
    # índice do grupo FaceBind (os grupos do objeto final = os do Genies; FaceBind já é um deles)
    gi_face = nomes_g.index('FaceBind')
    for v in bm.verts: mapa_c[v][lay_df][gi_face] = 1.0
    # ponte: colunas pelo ângulo em volta do eixo do pescoço
    ctr = sum((v.co for v in laco_g), Vector()) / len(laco_g)
    def ang(p): return math.atan2(p.x - ctr.x, -(p.y - ctr.y))
    C = [mapa_c[v] for v in laco_c]; G = [mapa_g[v] for v in laco_g]
    ac = np.array([ang(v.co) for v in C]); ag = np.array([ang(v.co) for v in G])
    # sentido igual nos dois laços
    def sentido(a): return np.sign(np.sum(np.angle(np.exp(1j * (np.roll(a, -1) - a)))))
    if sentido(ac) != sentido(ag): G = G[::-1]; ag = ag[::-1]; laco_g = laco_g[::-1]
    if sentido(ac) < 0: C = C[::-1]; ac = ac[::-1]; laco_c = laco_c[::-1]; G = G[::-1]; ag = ag[::-1]; laco_g = laco_g[::-1]
    # rotações para começar no mesmo ângulo
    ic = int(np.argmin(np.abs(np.angle(np.exp(1j * ac))))); ig = int(np.argmin(np.abs(np.angle(np.exp(1j * ag)))))
    C = C[ic:] + C[:ic]; laco_c = laco_c[ic:] + laco_c[:ic]; G = G[ig:] + G[:ig]; laco_g = laco_g[ig:] + laco_g[:ig]
    ac = np.unwrap([ang(v.co) for v in C]); ag = np.unwrap([ang(v.co) for v in G])
    ac -= ac[0]; ag -= ag[0]
    # parâmetro 0..1 ao longo de cada laço (por ângulo), para casar pontos
    tc = ac / (2 * math.pi); tg = ag / (2 * math.pi)
    # anéis intermediários: um ponto por vértice da cabeça (coluna), curva de Hermite até o ponto do anel do Genies no mesmo ângulo
    pos_g = np.array([v.co[:] for v in G]); tg_ext = np.r_[tg, 1.0]; pos_g_ext = np.vstack([pos_g, pos_g[:1]])
    dir_g = []
    for v0 in laco_g:
        desce = [e.other_vert(v0) for e in v0.link_edges if e.other_vert(v0).co.z < Z_GENIES - 1e-4]
        m = sum((x.co for x in desce), Vector()) / len(desce) if desce else v0.co - Vector((0, 0, 0.01))
        dir_g.append((m - v0.co).normalized())   # descendo
    dir_g = np.array([d[:] for d in dir_g]); dir_g_ext = np.vstack([dir_g, dir_g[:1]])
    colunas = []
    for k, vc in enumerate(C):
        t = tc[k] % 1.0
        j = int(np.searchsorted(tg_ext, t, side='right') - 1); j = min(max(j, 0), len(G) - 1)
        u = (t - tg_ext[j]) / max(1e-9, tg_ext[j + 1] - tg_ext[j])
        B = Vector(pos_g_ext[j] * (1 - u) + pos_g_ext[j + 1] * u)
        dB = Vector(dir_g_ext[j] * (1 - u) + dir_g_ext[j + 1] * u).normalized()
        A = vc.co.copy(); dA = dir_c[laco_c[k]]
        L = (A - B).length
        col = [vc]
        for i in range(1, ANEIS):
            s = i / ANEIS
            h00 = 2 * s ** 3 - 3 * s ** 2 + 1; h10 = s ** 3 - 2 * s ** 2 + s; h01 = -2 * s ** 3 + 3 * s ** 2; h11 = s ** 3 - s ** 2
            p = A * h00 + dA * (L * h10) + B * h01 + dB * (L * h11)
            nv = out.verts.new(p)
            # pesos: cabeça em cima, pescoço do Genies embaixo
            wc = 1 - passo(0.0, 1.0, s)
            gv = laco_g[j] if u < 0.5 else laco_g[(j + 1) % len(laco_g)]
            for gi, w in gv[dfg].items(): nv[lay_df][gi] = nv[lay_df].get(gi, 0) + w * (1 - wc)
            nv[lay_df][gi_face] = nv[lay_df].get(gi_face, 0) + wc
            col.append(nv)
        colunas.append((col, j, u))
    # faces: entre colunas vizinhas da cabeça (anéis 0..ANEIS-1), e o último anel liga no laço do Genies
    nC = len(colunas)
    for k in range(nC):
        (c0, j0, u0), (c1, j1, u1) = colunas[k], colunas[(k + 1) % nC]
        uv0 = uv_c[laco_c[k]]; uv1 = uv_c[laco_c[(k + 1) % nC]]
        for i in range(ANEIS - 1):
            q = [c0[i], c1[i], c1[i + 1], c0[i + 1]]
            try:
                f = out.faces.new(q); f.material_index = mat_c; f.smooth = True
                for l, uvx in zip(f.loops, (uv0, uv1, uv1, uv0)): l[lay_uv].uv = uvx
            except ValueError: pass
        # último anel -> laço do Genies: cada coluna aponta para o vértice do Genies mais perto no ângulo
        ga = j0 if u0 < 0.5 else (j0 + 1) % len(G); gb = j1 if u1 < 0.5 else (j1 + 1) % len(G)
        def face(vs, uvs):
            try:
                f = out.faces.new(vs); f.material_index = mat_c; f.smooth = True
                for l, uvx in zip(f.loops, uvs): l[lay_uv].uv = uvx
            except ValueError: pass
        if ga == gb:
            face([c0[-1], c1[-1], G[ga]], (uv0, uv1, uv0))
        else:
            passos = (gb - ga) % len(G)
            if passos > len(G) // 2: passos = 0   # volta errada (não deve acontecer)
            face([c0[-1], c1[-1], G[(ga + 1) % len(G)], G[ga]], (uv0, uv1, uv1, uv0))
            for q in range(1, passos):
                face([c1[-1], G[(ga + q + 1) % len(G)], G[(ga + q) % len(G)]], (uv1, uv1, uv1))
    bmesh.ops.recalc_face_normals(out, faces=out.faces[:])
    # ---------- 4) objeto final
    old = bpy.data.objects.get('Digo_cabeca')
    if old: bpy.data.objects.remove(old)
    mfin = bpy.data.meshes.new('Digo_cabeca'); out.to_mesh(mfin); out.free(); bg.free(); bm.free()
    cab_mat = bpy.data.materials.get('Digo_cabeca') or tmp.data.materials[0]
    mfin.materials.append(cab_mat); mfin.materials.append(g3.data.materials[0])
    col = bpy.data.collections['Digo_cabeca']
    ob = bpy.data.objects.new('Digo_cabeca', mfin); col.objects.link(ob)
    for n in nomes_g: ob.vertex_groups.new(name=n)
    arm = bpy.data.objects['Esq_Digo_genies']; ob.parent = arm
    mdf = ob.modifiers.new('Esqueleto', 'ARMATURE'); mdf.object = arm
    bpy.data.objects.remove(tmp, do_unlink=True)
    g3.hide_set(True); g3.hide_render = True
    # conferência: bordas abertas que sobraram no pescoço
    bmc = bmesh.new(); bmc.from_mesh(mfin)
    abertas = [e for e in bmc.edges if e.is_boundary and min(v.co.z for v in e.verts) < zc + 0.01 and max(v.co.z for v in e.verts) > Z_GENIES + 0.001]
    bmc.free()
    return dict(laco_cabeca=len(laco_c), laco_genies=len(laco_g), faces=len(mfin.polygons), bordas_abertas_pescoco=len(abertas))
