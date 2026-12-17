"""Peça de roupa sobre o corpo Genies, usando a roupa do ArtForge só como molde
de forma e de cor.

A peça é a própria malha do corpo na região coberta, empurrada ao longo da
normal até a superfície do molde (nunca menos que a FOLGA). Assim ela tem os
mesmos vértices e os mesmos pesos do corpo: dobra igual a ele e não atravessa a
pele. A cor vem do molde por bake.
"""
import bpy
import bmesh
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree


def _bvh(obj):
    bm = bmesh.new()
    dg = bpy.context.evaluated_depsgraph_get()
    bm.from_object(obj, dg)
    bm.transform(obj.matrix_world)
    t = BVHTree.FromBMesh(bm)
    bm.free()
    return t


def _vizinhos(me):
    viz = [[] for _ in me.vertices]
    for e in me.edges:
        a, b = e.vertices
        viz[a].append(b); viz[b].append(a)
    return viz


def osso_dominante(corpo):
    nomes = {g.index: g.name for g in corpo.vertex_groups}
    r = []
    for v in corpo.data.vertices:
        r.append(nomes[max(v.groups, key=lambda x: x.weight).group] if v.groups else '')
    return r


def mascara_coberta(corpo, molde, alcance=0.08, perto=0.03, regra=None, suavizar=3):
    """Vértices do corpo cobertos pelo molde: o raio da normal acerta o molde, ou o molde está perto."""
    bvh = _bvh(molde)
    me = corpo.data
    mw = corpo.matrix_world; n3 = mw.to_3x3()
    co = np.array([mw @ v.co for v in me.vertices])
    m = np.zeros(len(co), bool)
    for v in me.vertices:
        p = Vector(co[v.index]); nv = (n3 @ v.normal).normalized()
        hit = bvh.ray_cast(p - nv * 0.002, nv, alcance)[0]
        near = bvh.find_nearest(p, perto)[0]
        m[v.index] = hit is not None or near is not None
    if regra is not None:
        m &= regra(co, osso_dominante(corpo))
    viz = _vizinhos(me)
    for _ in range(suavizar):
        m = np.array([(m[i] + sum(m[viz[i]])) / (1 + len(viz[i])) > 0.5 if viz[i] else m[i] for i in range(len(m))])
    return m


def criar(corpo, molde, mascara, nome, folga=0.006, max_dist=0.07, suavizar=12, log=print):
    if nome in bpy.data.objects:
        bpy.data.objects.remove(bpy.data.objects[nome])
    ob = corpo.copy(); ob.data = corpo.data.copy(); ob.name = nome
    bpy.context.scene.collection.objects.link(ob)
    ob.matrix_world = corpo.matrix_world.copy()
    for md in list(ob.modifiers):
        if md.type != 'ARMATURE':
            ob.modifiers.remove(md)
    me = ob.data
    # o corpo Genies tem shape keys (rosto): na cópia, a forma exibida viria da Basis
    # e o afastamento escrito em v.co não apareceria
    if me.shape_keys:
        ob.shape_key_clear()
    bm = bmesh.new(); bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    fora = [f for f in bm.faces if not all(mascara[v.index] for v in f.verts)]
    bmesh.ops.delete(bm, geom=fora, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(me); bm.free()
    mw = ob.matrix_world; mwi = mw.inverted(); n3 = mw.to_3x3()
    bvh = _bvh(molde)
    n = len(me.vertices)
    co = np.array([mw @ v.co for v in me.vertices])
    nor = np.array([(n3 @ v.normal).normalized() for v in me.vertices])
    d = np.full(n, folga)
    conf = np.zeros(n)  # 1 = medida confiável (raio direto)
    for i in range(n):
        p, nv = Vector(co[i]), Vector(nor[i])
        perto, _, _, dp = bvh.find_nearest(p, max_dist)
        loc = bvh.ray_cast(p - nv * 0.01, nv, max_dist + 0.01)[0]
        dr = (loc - p).dot(nv) if loc is not None else None
        if dr is not None and dp is not None and dr < 1.6 * dp + 0.01:
            d[i] = max(dr, folga); conf[i] = 1
        elif perto is not None:
            d[i] = max((perto - p).dot(nv), folga); conf[i] = 0.5
    # suavização do CAMPO de afastamento (laplaciano), mantendo o mínimo de folga
    viz = _vizinhos(me)
    for _ in range(suavizar):
        media = np.array([d[viz[i]].mean() if viz[i] else d[i] for i in range(n)])
        d = np.maximum(0.5 * d + 0.5 * media, folga)
    novo = co + nor * d[:, None]
    # nenhuma camada do corpo (pele, regata, cueca embutidas no Genies) pode
    # ficar a menos de `folga` da peça: empurra para fora e suaviza o empurrão
    corpo_todo = _bvh(corpo)
    for _ in range(8):
        extra = np.zeros(n)
        for i in range(n):
            p = Vector(novo[i])
            loc, nb, _, _ = corpo_todo.find_nearest(p, 0.1)
            if loc is not None:
                sd = (p - loc).dot(nb)          # >0: fora da camada mais próxima
                if sd < folga:
                    extra[i] = folga - sd
        if extra.max() <= 1e-4:
            break
        for _ in range(3):
            extra = np.maximum(extra, np.array([0.7 * extra[viz[i]].max() if viz[i] else 0 for i in range(n)]))
        novo = novo + nor * extra[:, None]
        log(f'  empurrao extra max {extra.max()*100:.1f} cm')
    for i, v in enumerate(me.vertices):
        v.co = mwi @ Vector(novo[i])
    me.update()
    log(f'{nome}: {n} vertices, afastamento medio {d.mean()*100:.1f} cm, max {d.max()*100:.1f} cm, medidas diretas {int(conf.sum())}')
    # grupos que não são ossos saem
    return ob
