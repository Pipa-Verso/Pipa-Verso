# 29/10/2026 — pesos das fardas (NPCs gari/policial) copiados das peças Genies de referência do mesmo corpo,
# e versão masculina levada pelo deslocamento corpo F -> corpo M (mesma topologia, ~0,7 mm em média).
import bpy, bmesh, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform

REF = {'Camisa': 'Ref_camisa_social_{}_0_roupa', 'Calca': 'Ref_calca_social_{}_0_roupa', 'Bone': 'Ref_bone_{}_0_roupa'}
PELE = ('3_pele', '6_pele')
MAX_INF = 4


def colecao(nome, visivel=False):
    c = bpy.data.collections.get(nome) or bpy.data.collections.new(nome)
    if c.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(c)
    lc = bpy.context.view_layer.layer_collection.children.get(c.name)
    if lc: lc.hide_viewport = not visivel
    return c


def tris_corpo(s):
    """Triângulos da pele do corpo s ('F'/'M') em coordenadas do esqueleto (mesma ordem nos dois corpos)."""
    vs, ts = [], []
    for p in PELE:
        me = bpy.data.objects[f'Corpo_{s}_{p}'].data; me.calc_loop_triangles(); base = len(vs)
        vs += [v.co.copy() for v in me.vertices]; ts += [tuple(base + i for i in t.vertices) for t in me.loop_triangles]
    return vs, ts


def para_masculino(me):
    """Leva cada vértice da peça do corpo F para o corpo M: ponto mais perto na pele F -> mesmo ponto na pele M + afastamento."""
    vf, ts = tris_corpo('F'); vm, _ = tris_corpo('M')
    bvh = BVHTree.FromPolygons(vf, ts)
    for v in me.vertices:
        loc, nor, i, d = bvh.find_nearest(v.co)
        a, b, c = ts[i]
        q = barycentric_transform(loc, vf[a], vf[b], vf[c], vm[a], vm[b], vm[c])
        v.co = q + (v.co - loc)
    me.update()


def amarrar(o, esq):
    for m in [m for m in o.modifiers if m.type == 'ARMATURE']: o.modifiers.remove(m)
    mw = o.matrix_world.copy()
    o.parent = esq; o.matrix_world = mw
    md = o.modifiers.new('Esqueleto', 'ARMATURE'); md.object = esq
    return md


def copiar_pesos(o, ref):
    """Data Transfer (vértice <- face mais perto, interpolada) no espaço local dos dois (peça F e referência F coincidem)."""
    o.vertex_groups.clear()
    for g in ref.vertex_groups: o.vertex_groups.new(name=g.name)
    md = o.modifiers.new('pesos', 'DATA_TRANSFER'); md.object = ref; md.use_object_transform = False
    md.use_vert_data = True; md.data_types_verts = {'VGROUP_WEIGHTS'}; md.vert_mapping = 'POLYINTERP_NEAREST'
    md.layers_vgroup_select_src = 'ALL'; md.layers_vgroup_select_dst = 'NAME'
    with bpy.context.temp_override(object=o, active_object=o, selected_objects=[o]):
        bpy.ops.object.modifier_apply(modifier=md.name)


def limpar_pesos(o, suaviza=2):
    """Suaviza pela malha da própria peça, corta para 4 ossos e normaliza (o Unity usa 4 por vértice)."""
    me = o.data; nv = len(me.vertices); ng = len(o.vertex_groups)
    W = np.zeros((nv, ng))
    for v in me.vertices:
        for g in v.groups: W[v.index, g.group] = g.weight
    viz = [[] for _ in range(nv)]
    for e in me.edges: a, b = e.vertices; viz[a].append(b); viz[b].append(a)
    for _ in range(suaviza):
        N = np.array([W[l].mean(0) if l else W[i] for i, l in enumerate(viz)])
        W = W * 0.6 + N * 0.4
    idx = np.argsort(-W, axis=1)[:, :MAX_INF]
    W2 = np.zeros_like(W); r = np.arange(nv)[:, None]; W2[r, idx] = W[r, idx]
    W2[W2 < 0.01] = 0; s = W2.sum(1, keepdims=True); s[s == 0] = 1; W2 /= s
    for g in o.vertex_groups: g.remove(range(nv))
    for gi, g in enumerate(o.vertex_groups):
        col = W2[:, gi]
        for vi in np.nonzero(col)[0]: g.add([int(vi)], float(col[vi]), 'REPLACE')
    vazios = [g for gi, g in enumerate(o.vertex_groups) if not W2[:, gi].any()]
    for g in vazios: o.vertex_groups.remove(g)
    return int((W2.sum(1) == 0).sum())


def misturar_corpo(o, s='F', perto=0.015, longe=0.045, fonte=None, zmax=9.0):
    """Roupa justa segue os pesos do CORPO (mesmo ponto da pele, interpolado na face); roupa folgada fica com os da
    referência. Entre 'perto' e 'longe' a mistura é suave. Evita o corpo sair pela roupa na axila e na virilha."""
    vs, ts, W, nomes = [], [], [], []
    for c in (fonte or [bpy.data.objects[f'Corpo_{s}_{p}'] for p in PELE]):
        me = c.data; me.calc_loop_triangles(); base = len(vs)
        gn = [g.name for g in c.vertex_groups]
        for n in gn:
            if n not in nomes: nomes.append(n)
        vs += [v.co.copy() for v in me.vertices]
        for v in me.vertices: W.append({gn[g.group]: g.weight for g in v.groups})
        ts += [tuple(base + i for i in t.vertices) for t in me.loop_triangles]
    bvh = BVHTree.FromPolygons(vs, ts)
    for n in nomes:
        if n not in o.vertex_groups: o.vertex_groups.new(name=n)
    gi = {g.name: g.index for g in o.vertex_groups}; nv = len(o.data.vertices)
    R = np.zeros((nv, len(gi)))
    for v in o.data.vertices:
        for g in v.groups: R[v.index, g.group] = g.weight
    B = np.zeros_like(R); alfa = np.ones(nv)
    from mathutils.geometry import barycentric_transform
    U = (Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)))
    for v in o.data.vertices:
        loc, nor, ti, d = bvh.find_nearest(v.co)
        a, b, c = ts[ti]; w = barycentric_transform(loc, vs[a], vs[b], vs[c], *U)
        for k, wk in ((a, w.x), (b, w.y), (c, w.z)):
            for n, x in W[k].items(): B[v.index, gi[n]] += max(0.0, wk) * x
        alfa[v.index] = 1.0 if v.co.z > zmax else min(1.0, max(0.0, (d - perto) / (longe - perto)))
    s_ = B.sum(1, keepdims=True); s_[s_ == 0] = 1; B /= s_
    M = B * (1 - alfa[:, None]) + R * alfa[:, None]
    for g in o.vertex_groups: g.remove(range(nv))
    for n, k in gi.items():
        col = M[:, k]; g = o.vertex_groups[n]
        for vi in np.nonzero(col > 1e-4)[0]: g.add([int(vi)], float(col[vi]), 'REPLACE')
    return float((alfa < 1).mean())


PERNA_OSSOS = ('UpLegTwist1Bind', 'UpLegTwist2Bind', 'UpLegTwist3Bind', 'LegTwist1Bind', 'LegTwist2Bind', 'LegTwist3Bind',
               'FootBind', 'ToeBaseBind')


def lado_pernas(o, z_duro=0.60):
    """Abaixo da virilha cada perna da calça só obedece aos ossos da própria perna (em pé as coxas se encostam e o lado
    de dentro pegava peso da outra perna: no passo virava uma membrana esticada entre as pernas)."""
    nomes = {g.index: g.name for g in o.vertex_groups}; mexidos = 0
    # lado de cada vértice pela PERNA a que ele pertence (abaixo de 0,66 as pernas são malhas separadas; o lado de
    # dentro de uma perna passa ~3 mm do meio, então o sinal de x sozinho errava)
    me = o.data; viz = [[] for _ in me.vertices]
    for e in me.edges: a, b = e.vertices; viz[a].append(b); viz[b].append(a)
    lado = {}; z_sep = 0.66
    for s in range(len(me.vertices)):
        if s in lado or me.vertices[s].co.z >= z_sep: continue
        comp, pilha = [s], [s]; lado[s] = 0
        while pilha:
            v = pilha.pop()
            for w in viz[v]:
                if w not in lado and me.vertices[w].co.z < z_sep: lado[w] = 0; comp.append(w); pilha.append(w)
        sx = 1 if sum(me.vertices[i].co.x for i in comp) > 0 else -1
        for i in comp: lado[i] = sx
    for v in o.data.vertices:
        if v.index not in lado: continue          # acima das pernas separadas: a virilha segue o corpo
        sx = lado[v.index]
        oposto = 'Right' if sx > 0 else 'Left'
        k = 1.0 if v.co.z <= z_duro else max(0.0, (z_sep - v.co.z) / (z_sep - z_duro))
        tot = 0.0; ws = []
        for g in v.groups:
            n = nomes[g.group]; w = g.weight
            if n.startswith(oposto) and n[len(oposto):] in PERNA_OSSOS and w > 0:
                w *= (1 - k); mexidos += 1
            ws.append((g.group, w)); tot += w
        if tot <= 0: continue
        for gi, w in ws: o.vertex_groups[gi].add([v.index], w / tot, 'REPLACE')
    return mexidos


def barra_no_colo(o, z_topo=0.78, z_barra=0.65, teto=0.6, meia=0.10):
    """Camisa por fora: ao sentar/agachar a FRENTE da barra deita no colo e sobe com as coxas; as laterais acompanham
    em parte; as costas ficam com o quadril. Aumenta o peso das coxas de baixo da barra até a cintura."""
    nomes = [g.name for g in o.vertex_groups]
    def osso(n):
        if n not in o.vertex_groups: o.vertex_groups.new(name=n)
        return o.vertex_groups[n].index
    perna = {s: [osso(s + 'UpLegTwist1Bind'), osso(s + 'UpLegTwist2Bind')] for s in ('Left', 'Right')}
    todos_perna = {i for l in perna.values() for i in l}
    for v in o.data.vertices:
        z, x, y = v.co.z, v.co.x, v.co.y
        if z >= z_topo: continue
        f = min(1.0, (z_topo - z) / (z_topo - z_barra)) ** 0.8
        frente = 1.0 if y < -0.03 else (0.0 if y > 0.04 else (0.04 - y) / 0.07)
        lado = min(1.0, max(0.0, (abs(x) - 0.08) / 0.05))
        f *= max(frente, 0.6 * lado) * teto
        if f <= 0: continue
        w = {g.group: g.weight for g in v.groups}
        L = sum(w.get(i, 0) for i in todos_perna)
        alvo = L + (1 - L) * f
        if alvo <= L + 1e-4: continue
        resto = 1 - L; esc = (1 - alvo) / resto if resto > 1e-6 else 0
        novo = {i: (wi if i in todos_perna else wi * esc) for i, wi in w.items()}
        add = alvo - L
        sx = max(0.0, min(1.0, 0.5 + 0.5 * x / meia))   # frente: divide suave entre as duas coxas (não parte a carcela)
        for s, part in (('Left', sx), ('Right', 1 - sx)):
            a, b = perna[s]; novo[a] = novo.get(a, 0) + add * part * 0.75; novo[b] = novo.get(b, 0) + add * part * 0.25
        tot = sum(novo.values())
        for i, wi in novo.items(): o.vertex_groups[i].add([v.index], wi / tot, 'REPLACE')


def fazer(nome_f, s_peca, destino_m, col_m):
    """nome_f: objeto já no espaço do corpo F. Cria/atualiza nome_f (no Esq_F, pesos) e nome_f+'_M' (no Esq_M)."""
    o = bpy.data.objects[nome_f]; tipo = nome_f.split('_')[0]
    ref = bpy.data.objects[REF[tipo].format('F')]
    copiar_pesos(o, ref)
    if tipo != 'Bone': print(nome_f, 'justo', round(misturar_corpo(o), 2))
    if tipo == 'Camisa':
        # camada: por cima da calça, a camisa usa os pesos da calça logo embaixo (as duas dobram juntas na virilha)
        calca = bpy.data.objects[nome_f.replace('Camisa', 'Calca')]
        print(nome_f, 'sobre a calça', round(1 - misturar_corpo(o, perto=0.02, longe=0.09, fonte=[calca], zmax=0.80), 2))
    # barra_no_colo(o)  # 29/10: testado 2x — peso de osso não resolve sentar (passo piora); ver corretivo.py
    sem = limpar_pesos(o)
    if tipo == 'Calca': print(nome_f, 'pesos da outra perna tirados', lado_pernas(o))
    nm = nome_f + '_M'
    old = bpy.data.objects.get(nm)
    if old: bpy.data.objects.remove(old)
    om = o.copy(); om.data = o.data.copy(); om.name = nm; om.data.name = nm
    for c in om.users_collection: c.objects.unlink(om)
    col_m.objects.link(om)
    for m in [m for m in om.modifiers]: om.modifiers.remove(m)
    para_masculino(om.data)
    amarrar(o, bpy.data.objects['Esq_F']); om.parent = None; om.matrix_world.identity()
    amarrar(om, bpy.data.objects['Esq_M']); om.matrix_parent_inverse.identity(); om.location = (0, 0, 0)
    return sem
