# 30/10/2026 — Digo novo (Digo_Genies) APROVADO com a roupa 0 e os 3 conjuntos: leva ao Unity.
# Grava tools/digo_genies/unity/digo_genies2.fbx (esqueleto Esq_Digo_genies em repouso, na origem) com:
#   Digo_cabeca (formas EYES_* dos olhos; as __50 viram quadro intermediário no Unity),
#   Digo_corpo_<n> (pele do corpo sem os triângulos cobertos pela roupa n, como o escondeBase do Genies),
#   as peças de cada conjunto (forma 'Digo' já aplicada) presas ao esqueleto pelos pesos que já têm,
# mais as texturas em unity/tex e o manifesto unity/digo_genies2.json (conjunto -> objetos, material -> texturas).
import bpy, os, json, shutil
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

SAIDA = r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/unity/"
CONJ = {0: ['Camiseta_Digo_M', 'Bermuda_Digo_M'], 1: ['Camiseta_Q1_Digo_M', 'Bermuda_B2_Digo_M', 'Bone_N1_Digo_M'],
        2: ['Moletom_M5_Digo_M', 'Calca_C1_Digo_M'], 3: ['Camiseta_Q3_Digo_M', 'Bone_N3_Digo_M', 'Calca_C4_Digo_M']}
SEMPRE = ['Tenis_Digo_M', 'Meia_Digo_M']
DENTRO, FORA = 0.004, 0.06


def malha_final(o, arm):
    """Malha como aparece no repouso (formas aplicadas, sem o esqueleto), no espaço do esqueleto."""
    mods = [m for m in o.modifiers if m.type == 'ARMATURE']
    vis = [m.show_viewport for m in mods]
    for m in mods: m.show_viewport = False
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    for m, v in zip(mods, vis): m.show_viewport = v
    me.transform(arm.matrix_world.inverted() @ o.matrix_world)
    return me


def so_uv_render(me, triangular=True):
    # o FBX leva todas as camadas de UV e o Unity usa a 1ª como UV0: fica só a de render (moletom tinha 'local' antes)
    r = next((u for u in me.uv_layers if u.active_render), me.uv_layers.active)
    for u in [u for u in me.uv_layers if u != r]: me.uv_layers.remove(u)
    if triangular:   # n-gons na bermuda/calça impediam as tangentes do FBX (mapa normal)
        import bmesh
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.to_mesh(me); bm.free()


def lin2srgb(c):
    return c * 12.92 if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055


def novo(nome, me, src, arm, col):
    n = bpy.data.objects.new(nome, me); col.objects.link(n)
    for g in src.vertex_groups: n.vertex_groups.new(name=g.name)
    n.parent = arm; n.matrix_world = arm.matrix_world.copy()
    m = n.modifiers.new('Esqueleto', 'ARMATURE'); m.object = arm
    return n


def coberto(bvh, tn, q, n):
    o = q - n * DENTRO; dist = DENTRO + FORA
    for _ in range(4):
        hit, _, fi, d = bvh.ray_cast(o, n, dist)
        if hit is None: return False
        if tn[fi].dot(n) >= 0.3: return True
        o = hit + n * 1e-4; dist -= d + 1e-4
        if dist <= 0: return False
    return False


def recortar(me_corpo, roupas):
    vs, ts, tn = [], [], []
    for me in roupas:
        me.calc_loop_triangles(); b = len(vs)
        vs += [v.co.copy() for v in me.vertices]
        for t in me.loop_triangles: ts.append(tuple(i + b for i in t.vertices)); tn.append(t.normal.copy())
    bvh = BVHTree.FromPolygons(vs, ts)
    import bmesh
    bm = bmesh.new(); bm.from_mesh(me_corpo); bm.faces.ensure_lookup_table()
    fora = []
    for f in bm.faces:
        n = f.normal
        if n.length < 1e-9: continue
        pts = [v.co for v in f.verts] + [f.calc_center_median()]
        if all(coberto(bvh, tn, q, n) for q in pts): fora.append(f)
    total = len(bm.faces)
    bmesh.ops.delete(bm, geom=fora, context='FACES')
    bm.to_mesh(me_corpo); bm.free()
    return len(fora), total


def textura(m, pasta, usadas):
    r = {}
    if not (m and m.use_nodes): return r
    for nd in m.node_tree.nodes:
        if nd.type != 'TEX_IMAGE' or not nd.image or not nd.image.filepath: continue
        f = bpy.path.abspath(nd.image.filepath)
        if not os.path.exists(f): continue
        base = os.path.basename(f); low = base.lower()
        tipo = 'normal' if 'normal' in low else 'metal' if ('metal' in low or 'rough' in low) else 'cor'
        if nd.image.colorspace_settings.name == 'Non-Color' and tipo == 'cor': tipo = 'normal' if 'nor' in (nd.label + nd.name).lower() else tipo
        if base not in usadas: shutil.copy2(f, pasta + base); usadas.add(base)
        r[tipo] = base
    return r


def b2u(v):
    return [-v[0], v[2], -v[1]]


def malha_json(o, arm):
    """Malha no formato das peças do catálogo (espaço da malha do corpo base do Unity, u = (-x, z, -y)): por canto único
    (vértice, uv, normal); submalha por material; ossos *Bind pelos nomes + 4 pesos; formas (cabeça) como deltas."""
    me = o.data; me.calc_loop_triangles()
    ossos_esq = set(b.name for b in arm.data.bones)
    gnome = {g.index: g.name for g in o.vertex_groups if g.name in ossos_esq}
    usados = sorted({gnome[g.group] for v in me.vertices for g in v.groups if g.group in gnome and g.weight > 1e-4})
    oi = {n: i for i, n in enumerate(usados)}
    pv = []
    for v in me.vertices:
        ws = sorted(((g.weight, oi[gnome[g.group]]) for g in v.groups if g.group in gnome and g.weight > 1e-4), reverse=True)[:4]
        s_ = sum(w for w, _ in ws)
        if s_ <= 0: raise RuntimeError(f'{o.name}: vértice {v.index} sem peso')
        pv.append([(w / s_, i) for w, i in ws] + [(0.0, 0)] * (4 - len(ws)))
    uvl = me.uv_layers.active
    chave, vid, pos, nor, uv, wi, ww = {}, [], [], [], [], [], []
    subs = [[] for _ in range(max(1, len(me.materials)))]
    for t in me.loop_triangles:
        idx = []
        for li in t.loops:
            vi = me.loops[li].vertex_index
            n = tuple(round(c_, 4) for c_ in me.corner_normals[li].vector)
            u = tuple(round(c_, 6) for c_ in uvl.data[li].uv) if uvl else (0.0, 0.0)
            k = (vi, u, n)
            if k not in chave:
                chave[k] = len(pos); vid.append(vi); pos.append(b2u(me.vertices[vi].co)); nor.append(b2u(n)); uv.append(u)
                wi.append([i for _, i in pv[vi]]); ww.append([round(w, 5) for w, _ in pv[vi]])
            idx.append(chave[k])
        subs[min(t.material_index, len(subs) - 1)] += idx[::-1]
    formas = {}
    if me.shape_keys:
        base = me.shape_keys.reference_key
        for kb in me.shape_keys.key_blocks:
            if kb == base: continue
            d = [b2u(kb.data[vi].co - base.data[vi].co) for vi in vid]
            formas[kb.name] = [[round(x, 6) for x in v] for v in d]
    d = dict(nome=o.name, ossos=usados, pos=[[round(x, 6) for x in v] for v in pos], nor=[[round(x, 4) for x in v] for v in nor],
             uv=uv, wi=wi, ww=ww, sub=subs, mats=[m.name if m else '' for m in me.materials] or [''], formas=formas)
    with open(SAIDA + 'dados/' + o.name + '.json', 'w') as f: json.dump(d, f, separators=(',', ':'))
    return dict(vertices=len(pos), triangulos=sum(len(x) for x in subs) // 3, ossos=len(usados), formas=len(formas))


def exportar():
    ob = bpy.data.objects; arm = ob['Esq_Digo_genies']
    for m in [m for m in bpy.data.materials if m.name.startswith('Digo2_')]: bpy.data.materials.remove(m)   # sobras de rodadas anteriores
    os.makedirs(SAIDA + 'tex', exist_ok=True)
    col = bpy.data.collections.new('Exportar_Unity'); bpy.context.scene.collection.children.link(col)
    acao = arm.animation_data.action if arm.animation_data else None
    if arm.animation_data: arm.animation_data.action = None
    pose = {pb.name: pb.matrix_basis.copy() for pb in arm.pose.bones}
    for pb in arm.pose.bones: pb.matrix_basis = Matrix.Identity(4)
    mw = arm.matrix_world.copy(); arm.matrix_world = Matrix.Identity(4)
    bpy.context.view_layer.update()
    criados, man, usadas = [], dict(conjuntos={}, materiais={}, relatorio={}), set()
    try:
        # cabeça: cópia com as formas dos olhos (todas em 0)
        cab = ob['Digo_cabeca']; mc = cab.data.copy()
        for k in mc.shape_keys.key_blocks: k.value = 0.0
        mc.transform(arm.matrix_world.inverted() @ cab.matrix_world)
        so_uv_render(mc, triangular=False)
        hc = novo('Digo2_cabeca', mc, cab, arm, col); criados.append(hc)
        # peças (forma do Digo aplicada)
        pecas = {}
        for nome in SEMPRE + [p for l in CONJ.values() for p in l]:
            if nome in pecas: continue
            o = ob[nome]; me = malha_final(o, arm); so_uv_render(me)
            pecas[nome] = novo(nome.removesuffix('_M'), me, o, arm, col); criados.append(pecas[nome])
        # corpo por conjunto: sem a pele coberta
        corpo = ob['Digo_genies_6_pele']
        for n, lista in CONJ.items():
            me = malha_final(corpo, arm); so_uv_render(me)
            tirados, total = recortar(me, [pecas[p].data for p in lista + SEMPRE])
            c = novo(f'Digo_corpo_{n}', me, corpo, arm, col); criados.append(c)
            man['conjuntos'][str(n)] = [f'Digo_corpo_{n}'] + [pecas[p].name for p in lista + SEMPRE]
            man['relatorio'][f'corpo_{n}'] = f'{total - tirados}/{total} faces'
        man['cabeca'] = 'Digo2_cabeca'
        # materiais com nome próprio do Digo (o Unity cria um .mat por nome)
        copias = {}
        for c in criados:
            for i, m in enumerate(c.data.materials):
                if m is None: continue
                if m.name not in copias:
                    m2 = m.copy(); m2.name = 'Digo2_' + m.name.split('.')[0].removeprefix('F_'); copias[m.name] = m2
                m = copias[m.name]; c.data.materials[i] = m
                man['materiais'][m.name] = textura(m, SAIDA + 'tex/', usadas)
                if m.name not in man['materiais'] or not man['materiais'][m.name]:
                    bc = m.node_tree.nodes.get('Principled BSDF') if m.use_nodes else None
                    cor = list(bc.inputs['Base Color'].default_value) if bc else list(m.diffuse_color)
                    man['materiais'][m.name] = dict(rgba=[round(lin2srgb(x), 4) for x in cor[:3]] + [1.0])
        man['faces'] = {c.name: len(c.data.polygons) for c in criados}
        man['formas_cabeca'] = [k.name for k in mc.shape_keys.key_blocks]
        os.makedirs(SAIDA + 'dados', exist_ok=True)
        for c in criados: man['relatorio'][c.name] = malha_json(c, arm)
        with open(SAIDA + 'digo_genies2.json', 'w', encoding='utf-8') as f: json.dump(man, f, ensure_ascii=False, indent=1)
        return man
    finally:
        for c in criados:
            me = c.data; bpy.data.objects.remove(c); bpy.data.meshes.remove(me)
        for m in list(locals().get('copias', {}).values()): bpy.data.materials.remove(m)
        bpy.data.collections.remove(col)
        arm.matrix_world = mw
        for pb in arm.pose.bones: pb.matrix_basis = pose[pb.name]
        if acao: arm.animation_data.action = acao
        bpy.context.view_layer.update()
