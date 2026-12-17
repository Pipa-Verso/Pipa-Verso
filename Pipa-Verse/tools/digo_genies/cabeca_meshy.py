# 29/10/2026 — ordem do Eduardo: "coloque a cabeça do Meshy no corpo do Genies". A cabeça do Digo de referência (com cabelo,
# olhos, boca e textura) é cortada logo acima da gola, reduzida, encaixada no pescoço do corpo Genies e presa aos ossos da
# cabeça; o pescoço do Genies é cortado logo acima da junção (fica escondido dentro do pescoço da cabeça nova).
import bpy, bmesh, numpy as np
from mathutils import Matrix, Vector
from mathutils.kdtree import KDTree

Z_CORTE = 1.192          # no Digo de referência: logo abaixo do queixo (acima da gola e da sombra dela)
Z_JUNTA = 1.180          # no corpo Genies: altura onde a cabeça encaixa (pescoço do Genies sobe até aqui)
Z_FICA = 1.235           # pescoço do Genies fica até debaixo do queixo do Digo (escondido pela cabeça nova)
TRIS = 32000             # orçamento da cabeça (cabelo incluso)


def passo(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def cor_vertices(me):
    img = [n.image for m in me.materials for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image
           and not any(k in n.image.name.lower() for k in ('normal', 'metal', 'rough'))][0]
    W, H = img.size; px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
    uv = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
    vi = np.zeros(len(me.loops), dtype=np.int64); me.loops.foreach_get('vertex_index', vi)
    cor = np.zeros((len(me.vertices), 3)); cor[vi] = px[np.clip((uv[:, 1] * H).astype(int), 0, H - 1), np.clip((uv[:, 0] * W).astype(int), 0, W - 1), :3]
    return cor


def anel(P, z, faixa=0.004):
    s = P[np.abs(P[:, 2] - z) < faixa]
    c = np.array([(s[:, 0].max() + s[:, 0].min()) / 2, (s[:, 1].max() + s[:, 1].min()) / 2])
    return c, s


def fazer():
    mo = bpy.data.objects['Molde_Digo']; mo.matrix_world = Matrix()
    # 1) cópia só da cabeça
    cor0 = cor_vertices(mo.data)
    camiseta = (cor0[:, 1] < cor0[:, 0] * 0.22) & (cor0[:, 2] < cor0[:, 0] * 0.30) & (cor0[:, 0] > 0.35)   # vermelho forte da camiseta
    bm = bmesh.new(); bm.from_mesh(mo.data); bm.verts.ensure_lookup_table()
    resto_gola = (cor0[:, 1] < cor0[:, 0] * 0.30) & (cor0[:, 0] > 0.30)   # traço avermelhado da gola, só no pé do pescoço
    fora = [v for v in bm.verts if v.co.z < Z_CORTE or (camiseta[v.index] and v.co.z < Z_CORTE + 0.03)
            or (resto_gola[v.index] and v.co.z < Z_CORTE + 0.025)]
    bmesh.ops.delete(bm, geom=fora, context='VERTS')
    # a malha do Meshy vem em centenas de pedaços com vértices repetidos nas costuras: solda antes de reduzir
    # (senão a redução abre as costuras e ficam buracos na pele)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0002)
    # pedaços soltos pequenos (sobra de gola) saem; cabelo solto (escuro, alto) fica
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
    lixo = [v for il in ilhas if len(il) < 400 and min(x.co.z for x in il) < Z_CORTE + 0.03 for v in il]
    bmesh.ops.delete(bm, geom=lixo, context='VERTS')
    # pedaços soltos (sobras de ombro/gola) saem: fica a maior peça ligada + o que está acima do queixo (cabelo solto)
    me = bpy.data.meshes.new('Digo_cabeca'); bm.to_mesh(me); bm.free()
    for m in mo.data.materials: me.materials.append(m)
    old = bpy.data.objects.get('Digo_cabeca')
    if old: bpy.data.objects.remove(old)
    col = bpy.data.collections.get('Digo_cabeca') or bpy.data.collections.new('Digo_cabeca')
    if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
    ob = bpy.data.objects.new('Digo_cabeca', me); col.objects.link(ob)
    n0 = len(me.polygons)
    # 2) reduz (mantém UV e textura)
    bpy.context.view_layer.objects.active = ob
    for o in bpy.context.view_layer.objects: o.select_set(False)
    ob.select_set(True)
    md = ob.modifiers.new('Reduzir', 'DECIMATE'); md.ratio = min(1.0, TRIS / max(1, sum(len(p.vertices) - 2 for p in me.polygons)))
    bpy.ops.object.modifier_apply(modifier=md.name)
    me = ob.data
    # 3) encaixe: centro do pescoço da cabeça no centro do pescoço do Genies, na altura da junta
    P = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get('co', P); P = P.reshape(-1, 3)
    G3 = bpy.data.objects['Digo_genies_3_pele']
    Gk = np.array([v.co[:] for v in G3.data.shape_keys.key_blocks['Digo'].data])
    # alinha pela nuca (o queixo atrapalha o centro do anel na frente)
    corh = cor_vertices(me); peleh = (corh[:, 1] > corh[:, 0] * 0.42) & (corh.mean(1) > 0.25)
    cm, sm = anel(P[(np.abs(P[:, 0]) < 0.09) & peleh], Z_CORTE + 0.004)
    cg, sg = anel(Gk[(np.abs(Gk[:, 0]) < 0.09)], Z_JUNTA)
    nuca_m = np.percentile(P[(np.abs(P[:, 2] - Z_CORTE - 0.004) < 0.004) & (np.abs(P[:, 0]) < 0.03) & peleh][:, 1], 95)
    nuca_g = np.percentile(Gk[(np.abs(Gk[:, 2] - Z_JUNTA) < 0.004) & (np.abs(Gk[:, 0]) < 0.03)][:, 1], 95)
    # medido pela nuca na rodada conferida (k6, 29/10) e fixado: a medida automática variava com a redução (±5 cm)
    d = Vector((0.0, 0.0675, Z_JUNTA - Z_CORTE))
    cg = np.array([cg[0], cg[1]])
    me.transform(Matrix.Translation(d)); P += np.array(d)
    # 4) borda do pescoço: os 2 cm de baixo encostam no pescoço do Genies (raio dele + 1,5 mm), sem degrau
    arv = KDTree(len(Gk))
    for i, p in enumerate(Gk): arv.insert(p, i)
    arv.balance()
    cg3 = np.array([cg[0], cg[1]])
    rad_g = {}
    for z in np.arange(Z_JUNTA - 0.01, Z_JUNTA + 0.03, 0.002):
        _, s = anel(Gk[(np.abs(Gk[:, 0]) < 0.09) & (np.abs(Gk[:, 1] - cg[1]) < 0.09)], z, 0.003)
        rad_g[round(z, 3)] = s
    w = 1 - passo(Z_JUNTA + 0.002, Z_JUNTA + 0.022, P[:, 2])
    for i in np.where(w > 0)[0]:
        p = P[i]; v2 = p[:2] - cg3; ang = np.arctan2(v2[1], v2[0])
        s = rad_g[min(rad_g, key=lambda k: abs(k - p[2]))]
        a2 = np.arctan2(s[:, 1] - cg3[1], s[:, 0] - cg3[0])
        j = np.argmin(np.abs(np.angle(np.exp(1j * (a2 - ang)))))
        rg = np.hypot(*(s[j, :2] - cg3)) + 0.0015
        r = np.linalg.norm(v2)
        alvo = cg3 + v2 / max(r, 1e-6) * max(rg, r * 0 + rg)
        P[i, :2] = P[i, :2] * (1 - w[i]) + alvo * w[i]
    me.vertices.foreach_set('co', P.ravel()); me.update()
    # fundo da cabeça tampado (nenhuma fresta debaixo do queixo); a tampa usa o UV da pele da borda
    bmt = bmesh.new(); bmt.from_mesh(me); uvl = bmt.loops.layers.uv.active
    uv_v = {}
    for f in bmt.faces:
        for l in f.loops: uv_v.setdefault(l.vert.index, l[uvl].uv.copy())
    borda = [e for e in bmt.edges if e.is_boundary and max(v.co.z for v in e.verts) < Z_JUNTA + 0.03]
    novas = bmesh.ops.holes_fill(bmt, edges=borda, sides=4000)['faces']
    for f in novas:
        for l in f.loops:
            if l.vert.index in uv_v: l[uvl].uv = uv_v[l.vert.index]
    bmesh.ops.triangulate(bmt, faces=novas)
    bmt.to_mesh(me); bmt.free(); me.update()
    P = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get('co', P); P = P.reshape(-1, 3)
    # 5) pesos: perto do pescoço iguais aos do pescoço do Genies; do queixo para cima, cabeça (FaceBind)
    nomes = [g.name for g in G3.vertex_groups]
    W = np.zeros((len(Gk), len(nomes)))
    for v in G3.data.vertices:
        for e in v.groups: W[v.index, e.group] = e.weight
    grupos = {n: ob.vertex_groups.new(name=n) for n in set(nomes) | {'FaceBind'}}
    wf = passo(Z_JUNTA + 0.015, Z_JUNTA + 0.05, P[:, 2])
    for i, p in enumerate(P):
        if wf[i] < 1:
            _, j, _ = arv.find(p)
            for k in np.nonzero(W[j])[0]:
                grupos[nomes[k]].add([i], float(W[j, k] * (1 - wf[i])), 'ADD')
        if wf[i] > 0: grupos['FaceBind'].add([i], float(wf[i]), 'ADD')
    arm = bpy.data.objects['Esq_Digo_genies']
    ob.parent = arm; m2 = ob.modifiers.new('Esqueleto', 'ARMATURE'); m2.object = arm
    me.shade_smooth()
    # 6) pescoço do Genies cortado logo acima da junta (fica dentro da cabeça nova); rosto, olhos e boca do Genies saem
    # (sem apagar: grupo 'fica' + modificador Máscara; na exportação o corte vira malha)
    fica = G3.vertex_groups.get('fica') or G3.vertex_groups.new(name='fica')
    fica.add([int(i) for i in np.where(Gk[:, 2] <= Z_FICA)[0]], 1.0, 'REPLACE')
    fora_ = [int(i) for i in np.where(Gk[:, 2] > Z_FICA)[0]]
    if fora_: fica.remove(fora_)
    mk = G3.modifiers.get('Corte') or G3.modifiers.new('Corte', 'MASK'); mk.vertex_group = 'fica'
    for n in ('0_boca', '1_boca', '2_boca', '4_olhoD', '5_olhoE', '9_sobrancelha', '10_cilios'):
        o = bpy.data.objects['Digo_genies_' + n]; o.hide_set(True); o.hide_render = True
    # 7) pele do corpo na cor da pele da cabeça
    cor = cor_vertices(me)
    pel = cor[(cor[:, 1] > cor[:, 0] * 0.42) & (cor.mean(1) > 0.30) & (cor[:, 0] > cor[:, 2] * 1.3)]
    tom = np.median(pel, 0) ** 2.2   # pixel da textura (sRGB) -> cor linear do material
    for o in bpy.data.collections['Digo_genies'].objects:
        if o.get('papel') == 'pele':
            b = o.data.materials[0].node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*tom, 1)
    return dict(faces_antes=n0, faces=len(me.polygons), desloc=[round(x, 4) for x in d], tom=[round(float(x), 3) for x in tom])
