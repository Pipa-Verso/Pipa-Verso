# 29/10/2026 — pele do Digo como UMA malha contínua (o Eduardo: "não fica colocando camada sob camada, faz do jeito certo").
# Corpo Genies (pele 6, forma do Digo aplicada) + cabeça do Digo de referência (cortada num plano onde a pele dá a volta) +
# pescoço novo modelado pela ponte entre os dois laços (Bridge Edge Loops, interpolação de superfície: segue a curvatura das
# duas pontas). O pedaço de cabeça/pescoço do Genies (pele 3) sai inteiro. Nada sobreposto.
import bpy, bmesh, numpy as np
from mathutils import Matrix, Vector
import cabeca_meshy as CM, pescoco as PC

CORTES = 8


def lacos(bm, filtro):
    """Laços de borda (listas de vértices) cujas arestas passam no filtro."""
    ed = [e for e in bm.edges if e.is_boundary and filtro(e)]
    viz = {}
    for e in ed:
        a, b = e.verts; viz.setdefault(a, []).append(b); viz.setdefault(b, []).append(a)
    vistos, out = set(), []
    for v0 in viz:
        if v0 in vistos: continue
        laco = [v0]; vistos.add(v0); ant, cur = None, v0
        while True:
            prox = [n for n in viz[cur] if n is not ant and n not in vistos]
            if not prox: break
            ant, cur = cur, prox[0]; laco.append(cur); vistos.add(cur)
        fechado = laco[0] in viz[laco[-1]] and len(laco) > 2
        out.append((laco, fechado))
    return out


def fazer():
    # --- cabeça (mesma preparação do pescoco.py: solda, reduz, corta no plano, desloca)
    mo = bpy.data.objects['Molde_Digo']; mo.matrix_world = Matrix()
    cor0 = CM.cor_vertices(mo.data)
    camiseta = (cor0[:, 1] < cor0[:, 0] * 0.30) & (cor0[:, 2] < cor0[:, 0] * 0.40) & (cor0[:, 0] > 0.30)
    bm = bmesh.new(); bm.from_mesh(mo.data); bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < PC.Z_CABECA - 0.04 or (camiseta[v.index] and v.co.z < 1.235)], context='VERTS')
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0002)
    me = bpy.data.meshes.new('tmp_cab'); bm.to_mesh(me); bm.free()
    for m in mo.data.materials: me.materials.append(m)
    tmp = bpy.data.objects.new('tmp_cab', me); bpy.context.scene.collection.objects.link(tmp)
    bpy.context.view_layer.objects.active = tmp
    for o in bpy.context.view_layer.objects: o.select_set(False)
    tmp.select_set(True)
    md = tmp.modifiers.new('Reduzir', 'DECIMATE'); md.ratio = min(1.0, PC.TRIS / max(1, sum(len(p.vertices) - 2 for p in me.polygons)))
    bpy.ops.object.modifier_apply(modifier=md.name)
    bm = bmesh.new(); bm.from_mesh(tmp.data)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, PC.Z_CABECA), plane_no=(0, 0, 1), clear_inner=True)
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
    bmesh.ops.delete(bm, geom=[v for il in ilhas if il is not maior and min(x.co.z for x in il) < PC.Z_CABECA + 0.04 for v in il], context='VERTS')
    bmesh.ops.transform(bm, matrix=Matrix.Translation(PC.DESLOC), verts=bm.verts[:])
    zc = PC.Z_CABECA + PC.DESLOC.z
    # --- base do pescoço do Genies (pele 3, que se encaixa no corpo como em todo avatar Genies), cortada num plano;
    #     o anel do corte (10 vértices) é subdividido e arredondado para a ponte não ficar facetada
    corpo = bpy.data.objects['Digo_genies_3_pele']
    Pb = np.array([x.co[:] for x in corpo.data.shape_keys.key_blocks['Digo'].data])
    bc = bmesh.new(); bc.from_mesh(corpo.data); bc.verts.ensure_lookup_table()
    for v in bc.verts: v.co = Vector(Pb[v.index])
    for lay in list(bc.verts.layers.shape): bc.verts.layers.shape.remove(lay)
    bmesh.ops.bisect_plane(bc, geom=bc.verts[:] + bc.edges[:] + bc.faces[:], plane_co=(0, 0, PC.Z_GENIES), plane_no=(0, 0, 1), clear_outer=True)
    anel = [e for e in bc.edges if e.is_boundary and all(abs(v.co.z - PC.Z_GENIES) < 1e-4 for v in e.verts)]
    antes_pos = np.array([v.co[:] for v in {v for e in anel for v in e.verts}])
    bmesh.ops.subdivide_edges(bc, edges=anel, cuts=3)
    bmesh.ops.triangulate(bc, faces=[f for f in bc.faces if len(f.verts) > 4])
    # arredonda: cada vértice novo do anel vai para a elipse que passa pelos vértices originais (centro e raios do anel)
    anel_v = [v for v in bc.verts if abs(v.co.z - PC.Z_GENIES) < 1e-4 and v.is_boundary]
    q = antes_pos; cx, cy = q[:, 0].mean(), q[:, 1].mean()
    antes = {v for v in anel_v if np.min(np.linalg.norm(antes_pos - np.array(v.co[:]), axis=1)) < 1e-6}
    import math
    ang_o = np.array([math.atan2(p[1] - cy, p[0] - cx) for p in antes_pos]); rad_o = np.array([math.hypot(p[0] - cx, p[1] - cy) for p in antes_pos])
    ordem = np.argsort(ang_o); ang_o, rad_o = ang_o[ordem], rad_o[ordem]
    A = np.r_[ang_o - 2 * math.pi, ang_o, ang_o + 2 * math.pi]; Rr = np.r_[rad_o, rad_o, rad_o]
    from numpy import interp
    for v in anel_v:
        if v in antes: continue
        a_ = math.atan2(v.co.y - cy, v.co.x - cx)
        # raio por interpolação cúbica (Catmull-Rom) entre os vértices originais vizinhos
        k = np.searchsorted(A, a_); p0, p1, p2, p3 = Rr[k - 2], Rr[k - 1], Rr[k], Rr[k + 1]
        t = (a_ - A[k - 1]) / (A[k] - A[k - 1])
        r_ = 0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3)
        v.co.x = cx + r_ * math.cos(a_); v.co.y = cy + r_ * math.sin(a_)
    nomes = [g.name for g in corpo.vertex_groups]
    if 'FaceBind' not in nomes: nomes.append('FaceBind')
    gi_face = nomes.index('FaceBind')
    # --- tudo num bmesh só
    out = bmesh.new(); uv = out.loops.layers.uv.new('UVMap'); df = out.verts.layers.deform.new()
    MAT_CORPO, MAT_CABECA, MAT_PESCOCO = 0, 1, 2
    def copiar(src, mat, pesos_de=None, face_peso=False):
        mp = {}
        uvs = src.loops.layers.uv.active; dfs = src.verts.layers.deform.active
        for v in src.verts:
            nv = out.verts.new(v.co); mp[v] = nv
            if face_peso: nv[df][gi_face] = 1.0
            elif dfs is not None:
                for gi, w in v[dfs].items(): nv[df][gi] = w
        for f in src.faces:
            try:
                nf = out.faces.new([mp[v] for v in f.verts]); nf.material_index = mat; nf.smooth = True
                if uvs is not None:
                    for l, l0 in zip(nf.loops, f.loops): l[uv].uv = l0[uvs].uv
            except ValueError: pass
        return mp
    mp_b = copiar(bc, MAT_CORPO)
    mp_c = copiar(bm, MAT_CABECA, face_peso=True)
    # laços: cabeça = borda no plano do corte; corpo = a abertura do pescoço (laço fechado em volta do pescoço)
    vc, vb = set(mp_c.values()), set(mp_b.values())
    lc = [l for l, f in lacos(out, lambda e: all(v in vc and abs(v.co.z - zc) < 2e-4 for v in e.verts)) if f]
    lb = [l for l, f in lacos(out, lambda e: all(v in vb and abs(v.co.z - PC.Z_GENIES) < 1e-4 for v in e.verts)) if f]
    laco_c = max(lc, key=len); laco_b = max(lb, key=len)
    # --- objeto final e ponte pelo operador do Blender (interpolação de superfície)
    old = bpy.data.objects.get('Digo_pele')
    if old: bpy.data.objects.remove(old)
    mfin = bpy.data.meshes.new('Digo_pele')
    for v in out.verts: v.select_set(False)
    for e in out.edges: e.select_set(False)
    for f in out.faces: f.select_set(False)
    sel = set(laco_c) | set(laco_b)
    for e in out.edges:
        if e.verts[0] in sel and e.verts[1] in sel and e.is_boundary: e.select_set(True)
    out.to_mesh(mfin); out.free(); bc.free(); bm.free()
    mfin.materials.append(corpo.data.materials[0])
    mfin.materials.append(bpy.data.materials.get('Digo_cabeca') or tmp.data.materials[0])
    mp = bpy.data.materials.get('Digo_pescoco') or bpy.data.materials.new('Digo_pescoco'); mp.use_nodes = True
    bsdf_c = corpo.data.materials[0].node_tree.nodes['Principled BSDF']
    b2 = mp.node_tree.nodes['Principled BSDF']; b2.inputs['Base Color'].default_value = bsdf_c.inputs['Base Color'].default_value[:]
    b2.inputs['Roughness'].default_value = bsdf_c.inputs['Roughness'].default_value
    mfin.materials.append(mp)
    col = bpy.data.collections['Digo_cabeca']
    for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True)
    ob = bpy.data.objects.new('Digo_pele', mfin); col.objects.link(ob)
    for n in nomes: ob.vertex_groups.new(name=n)
    bpy.data.objects.remove(tmp, do_unlink=True)
    bpy.context.view_layer.objects.active = ob
    for o in bpy.context.view_layer.objects: o.select_set(False)
    ob.select_set(True)
    nv0 = len(mfin.vertices); nf0 = len(mfin.polygons)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_mode(type='EDGE')
    ob.active_material_index = MAT_PESCOCO
    bpy.ops.mesh.bridge_edge_loops(type='SINGLE', use_merge=False, number_cuts=CORTES, interpolation='SURFACE',
                                   smoothness=1.0, profile_shape_factor=0.0)
    bpy.ops.object.material_slot_assign()   # faces da ponte (selecionadas) = pele do pescoço
    bpy.ops.object.mode_set(mode='OBJECT')
    # pesos do pescoço novo: do corpo embaixo para a cabeça em cima, pela altura
    me = ob.data
    zb = np.mean([v.co.z for v in laco_b]) if False else None
    P = np.array([v.co[:] for v in me.vertices])
    novos = list(range(nv0, len(me.vertices)))
    zb_ = PC.Z_GENIES
    from mathutils.kdtree import KDTree
    base_ids = [i for i in range(nv0) if abs(P[i, 2] - PC.Z_GENIES) < 0.002 and any(g.group != gi_face for g in me.vertices[i].groups)]
    kd = KDTree(len(base_ids))
    for k, i in enumerate(base_ids): kd.insert(P[i], k)
    kd.balance()
    for i in novos:
        t = min(1.0, max(0.0, (P[i, 2] - zb_) / (zc - zb_))); t = t * t * (3 - 2 * t)
        _, k, _ = kd.find(P[i]); j = base_ids[k]
        for g in me.vertices[j].groups:
            ob.vertex_groups[g.group].add([i], g.weight * (1 - t), 'ADD')
        ob.vertex_groups['FaceBind'].add([i], t, 'ADD')
    arm = bpy.data.objects['Esq_Digo_genies']; ob.parent = arm
    mdf = ob.modifiers.new('Esqueleto', 'ARMATURE'); mdf.object = arm
    o = bpy.data.objects['Digo_genies_3_pele']; o.hide_set(True); o.hide_render = True
    o6 = bpy.data.objects['Digo_genies_6_pele']; o6.hide_set(False); o6.hide_render = False
    bm2 = bmesh.new(); bm2.from_mesh(me)
    abertas = [e for e in bm2.edges if e.is_boundary and min(v.co.z for v in e.verts) > 1.15 and max(v.co.z for v in e.verts) < zc + 0.01 and all(abs(v.co.x) < 0.1 for v in e.verts)]
    bm2.free()
    return dict(laco_cabeca=len(laco_c), laco_corpo=len(laco_b), faces_ponte=len(me.polygons) - nf0, bordas_abertas_pescoco=len(abertas))
