"""Molda o corpo base a superficie do Hunyuan onde a pele aparece."""
import bpy
import bmesh
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from segmentar import PECAS
from transferir import vizinhos_vertices


def bvh_de_peca(hy, nomes):
    lab = np.empty(len(hy.data.polygons), dtype=np.int32)
    hy.data.attributes['peca'].data.foreach_get('value', lab)
    alvo = {PECAS.index(n) for n in nomes}
    bm = bmesh.new(); bm.from_mesh(hy.data); bm.transform(hy.matrix_world)
    bm.faces.ensure_lookup_table()
    apagar = [f for f in bm.faces if lab[f.index] not in alvo]
    bmesh.ops.delete(bm, geom=apagar, context='FACES')
    bvh = BVHTree.FromBMesh(bm)
    bm.free()
    return bvh


def moldar(corpo, hy, lab_corpo, max_dist=0.05, iter_difusao=60, folga_roupa=0.004):
    me = corpo.data
    mw = corpo.matrix_world; mwi = mw.inverted()
    pele = bvh_de_peca(hy, ['pele'])
    roupa = bvh_de_peca(hy, [p for p in PECAS if p != 'pele'])
    n = len(me.vertices)
    co = np.array([mw @ v.co for v in me.vertices])
    nor = np.array([(mw.to_3x3() @ v.normal).normalized() for v in me.vertices])
    d = np.zeros((n, 3))
    fixo = np.zeros(n, bool)
    i_pele = PECAS.index('pele')
    for i in range(n):
        if lab_corpo[i] != i_pele:
            continue
        loc, _, _, dist = pele.find_nearest(Vector(co[i]))
        if loc is not None and dist < max_dist:
            d[i] = np.array(loc) - co[i]
            fixo[i] = True
    viz = vizinhos_vertices(me)
    livres = [i for i in range(n) if not fixo[i] and viz[i]]
    for _ in range(iter_difusao):
        for i in livres:
            d[i] = d[viz[i]].mean(0)
    novo = co + d
    # sob a roupa: o corpo precisa ficar por dentro da superficie da roupa
    empurrados = 0
    for i in range(n):
        if lab_corpo[i] == i_pele:
            continue
        loc, nrm, _, dist = roupa.find_nearest(Vector(novo[i]))
        if loc is None:
            continue
        fora = np.dot(novo[i] - np.array(loc), np.array(nrm))  # >0: corpo fura a roupa
        if fora > -folga_roupa:
            novo[i] -= np.array(nrm) * (fora + folga_roupa)
            empurrados += 1
    for i, v in enumerate(me.vertices):
        v.co = mwi @ Vector(novo[i])
    me.update()
    return int(fixo.sum()), empurrados
