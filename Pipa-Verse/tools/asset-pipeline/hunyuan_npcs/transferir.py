"""Leva os rotulos de peca (face attr 'peca') do Hunyuan para os vertices do corpo base."""
import bpy
import numpy as np
from mathutils.bvhtree import BVHTree
from segmentar import PECAS, COR_PECA, vizinhanca_faces


def bvh_mundo(obj):
    import bmesh
    bm = bmesh.new(); bm.from_mesh(obj.data); bm.transform(obj.matrix_world)
    bvh = BVHTree.FromBMesh(bm)
    bm.free()
    return bvh


def vizinhos_vertices(me):
    viz = [[] for _ in me.vertices]
    for e in me.edges:
        a, b = e.vertices
        viz[a].append(b); viz[b].append(a)
    return viz


def rotular_corpo(corpo, hy, suavizar=3):
    me = corpo.data
    lab_hy = np.empty(len(hy.data.polygons), dtype=np.int32)
    hy.data.attributes['peca'].data.foreach_get('value', lab_hy)
    bvh = bvh_mundo(hy)
    mw = corpo.matrix_world
    lab = np.zeros(len(me.vertices), dtype=np.int32)
    dist = np.zeros(len(me.vertices))
    for v in me.vertices:
        loc, nor, f, d = bvh.find_nearest(mw @ v.co)
        lab[v.index] = lab_hy[f] if f is not None else 0
        dist[v.index] = d if d is not None else 1
    viz = vizinhos_vertices(me)
    for _ in range(suavizar):
        novo = lab.copy()
        for i, vs in enumerate(viz):
            if vs:
                c = np.bincount(lab[vs + [i]], minlength=len(PECAS))
                novo[i] = c.argmax()
        lab = novo
    for nome in PECAS:
        g = corpo.vertex_groups.get('peca_' + nome) or corpo.vertex_groups.new(name='peca_' + nome)
        g.remove(list(range(len(me.vertices))))
        idx = np.nonzero(lab == PECAS.index(nome))[0].tolist()
        if idx:
            g.add(idx, 1.0, 'REPLACE')
    if 'diag' in me.color_attributes:
        me.color_attributes.remove(me.color_attributes['diag'])
    ca = me.color_attributes.new('diag', 'BYTE_COLOR', 'POINT')
    ca.data.foreach_set('color', np.array([COR_PECA[PECAS[j]] + (1.0,) for j in lab]).ravel())
    me.color_attributes.active_color = ca
    return lab, dist
