"""Cria uma peca de roupa a partir da topologia do corpo base.

A regiao do corpo coberta pela peca (rotulos + barras cortadas em planos) e
duplicada, e cada vertice e empurrado ao longo da normal ate a superficie
daquela peca no Hunyuan. Os pesos de skin sao os do proprio corpo (mesmos
vertices), entao a roupa deforma igual ao corpo e nao atravessa a pele.
"""
import bpy
import bmesh
import numpy as np
from mathutils import Vector
from segmentar import PECAS
from moldar import bvh_de_peca
from transferir import vizinhos_vertices


def rotulos_vertices(corpo):
    me = corpo.data
    lab = np.zeros(len(me.vertices), dtype=np.int32)
    gidx = {corpo.vertex_groups['peca_' + n].index: i for i, n in enumerate(PECAS)
            if ('peca_' + n) in corpo.vertex_groups}
    for v in me.vertices:
        for g in v.groups:
            if g.group in gidx:
                lab[v.index] = gidx[g.group]
    return lab


def mascara(corpo, regra):
    """regra(pos_mundo_array, rotulos) -> bool por vertice."""
    mw = np.array(corpo.matrix_world)
    co = np.array([v.co[:] for v in corpo.data.vertices]) @ mw[:3, :3].T + mw[:3, 3]
    gb = corpo.vertex_groups['body'].index
    no_corpo = np.array([any(g.group == gb for g in v.groups) for v in corpo.data.vertices])
    return regra(co, rotulos_vertices(corpo)) & no_corpo  # sem as malhas auxiliares ocultas do MPFB


def criar_peca(corpo, hy, peca, mask, nome, folga=0.004, max_dist=0.08, espessura=0.003,
               suavizar=8, contexto=None):
    if nome in bpy.data.objects:
        bpy.data.objects.remove(bpy.data.objects[nome])
    ob = corpo.copy(); ob.data = corpo.data.copy(); ob.name = nome
    bpy.context.scene.collection.objects.link(ob)
    for m in list(ob.modifiers):
        if m.type != 'ARMATURE':
            ob.modifiers.remove(m)
    me = ob.data
    # so as faces com todos os vertices na mascara
    bm = bmesh.new(); bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    fora = [f for f in bm.faces if not all(mask[v.index] for v in f.verts)]
    bmesh.ops.delete(bm, geom=fora, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(me); bm.free()
    # grupos que nao sao ossos saem
    for g in list(ob.vertex_groups):
        if g.name.startswith(('peca_', 'body', 'joint', 'helper')) or g.name in ('Left', 'Right', 'Mid'):
            ob.vertex_groups.remove(g)
    mw = ob.matrix_world; mwi = mw.inverted()
    bvh = bvh_de_peca(hy, [peca])
    n = len(me.vertices)
    co = np.array([mw @ v.co for v in me.vertices])
    nor = np.array([(mw.to_3x3() @ v.normal).normalized() for v in me.vertices])
    d = np.zeros(n)
    acertos = 0
    for i in range(n):
        p, nv = Vector(co[i]), Vector(nor[i])
        perto, _, _, d_perto = bvh.find_nearest(p, max_dist)
        loc, _, _, _ = bvh.ray_cast(p - nv * 0.01, nv, max_dist + 0.01)
        d_raio = (loc - p).dot(nv) if loc is not None else None
        # o raio so vale se nao atravessou um vao ate outra parte da roupa
        if d_raio is not None and d_perto is not None and d_raio < max(1.6 * d_perto + 0.01, 0.04):
            d[i] = max(d_raio, folga); acertos += 1
        elif perto is not None:
            d[i] = max((perto - p).dot(nv), folga)
        else:
            d[i] = folga
    viz = vizinhos_vertices(me)
    for _ in range(suavizar):           # tira o ruido da superficie do Hunyuan
        d = np.array([0.5 * d[i] + 0.5 * d[viz[i]].mean() if viz[i] else d[i] for i in range(n)])
    d = np.maximum(d, folga)
    novo = co + nor * d[:, None]
    for i, v in enumerate(me.vertices):
        v.co = mwi @ Vector(novo[i])
    me.update()
    return ob, acertos, n


def dar_espessura(ob, contexto, espessura=0.003):
    """Depois da textura: o solidify copia a UV, entao a parede interna herda a cor."""
    sol = ob.modifiers.new('espessura', 'SOLIDIFY')
    sol.thickness = espessura; sol.offset = -1.0; sol.use_rim = True
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    with bpy.context.temp_override(**contexto):
        bpy.ops.object.modifier_move_to_index(modifier='espessura', index=0)
        bpy.ops.object.modifier_apply(modifier='espessura')


def texturizar(ob, projetor, nome_img, contexto, res=1024, distancia=0.03):
    """UV propria (a do MPFB tem ilhas sobrepostas), material e bake das fotos."""
    import bake as BK
    if nome_img in bpy.data.images:
        bpy.data.images.remove(bpy.data.images[nome_img])
    img = BK.uv_e_material(ob, nome_img, res, contexto)
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    bpy.context.view_layer.objects.active = ob
    BK.bake_de(projetor, ob, img, contexto, distancia=distancia)
    projetor.hide_set(True)
    return img


def medidas_peca(hy, peca):
    """Centros das faces daquela peca no Hunyuan."""
    from segmentar import PECAS as P
    lab = np.empty(len(hy.data.polygons), dtype=np.int32); hy.data.attributes['peca'].data.foreach_get('value', lab)
    cen = np.empty(len(hy.data.polygons) * 3); hy.data.polygons.foreach_get('center', cen)
    mw = np.array(hy.matrix_world)
    cen = cen.reshape(-1, 3) @ mw[:3, :3].T + mw[:3, 3]
    return cen[lab == P.index(peca)]


def vestir(corpo, hy, projetor, peca, regra, nome, contexto, res=1024, espessura=0.003):
    ob, ac, n = criar_peca(corpo, hy, peca, mascara(corpo, regra), nome, contexto=contexto)
    texturizar(ob, projetor, nome + '_cor', contexto, res=res)
    dar_espessura(ob, contexto, espessura)
    return ob, ac, n
