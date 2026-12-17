"""Recolhe o corpo para dentro das roupas do Hunyuan onde ele fura o tecido."""
import bpy
import numpy as np
from mathutils import Vector
from moldar import bvh_de_peca
from transferir import vizinhos_vertices
from segmentar import PECAS


def recolher(corpo, hy, pecas, folga=0.005, alcance=0.06, suavizar=6, z_min=0.12, z_max=0.98):
    me = corpo.data
    mw = corpo.matrix_world; mwi = mw.inverted()
    bvh = bvh_de_peca(hy, pecas)
    gb = corpo.vertex_groups['body'].index
    n = len(me.vertices)
    co = np.array([mw @ v.co for v in me.vertices])
    nor = np.array([(mw.to_3x3() @ v.normal).normalized() for v in me.vertices])
    d = np.zeros(n)
    ativo = np.zeros(n, bool)
    for v in me.vertices:
        if not any(g.group == gb for g in v.groups):
            continue
        i = v.index
        if not (z_min < co[i][2] < z_max):
            continue  # gola e pes: bordas finas geram espinhos; ficam por conta da roupa
        p, nv = Vector(co[i]), Vector(nor[i])
        fora, _, _, _ = bvh.ray_cast(p + nv * 0.0005, nv, alcance)      # tecido por fora: ok
        dentro, _, _, _ = bvh.ray_cast(p - nv * 0.0005, -nv, alcance)   # tecido por dentro: furou
        if dentro is not None and fora is None:
            d[i] = -((p - dentro).length + folga)
            ativo[i] = True
        elif fora is not None and (fora - p).length < folga:
            d[i] = -(folga - (fora - p).length)
            ativo[i] = True
    viz = vizinhos_vertices(me)
    for _ in range(suavizar):
        d = np.array([min(d[i], 0.6 * d[viz[i]].mean() + 0.4 * d[i]) if viz[i] else d[i] for i in range(n)])
    novo = co + nor * d[:, None]
    for i, v in enumerate(me.vertices):
        if d[i] < 0:
            v.co = mwi @ Vector(novo[i])
    me.update()
    # relaxa so a regiao mexida (sem degraus)
    vg = corpo.vertex_groups.get('_recolhido') or corpo.vertex_groups.new(name='_recolhido')
    vg.add([i for i in range(n) if d[i] < 0], 1.0, 'REPLACE')
    sm = corpo.modifiers.new('relaxar', 'SMOOTH'); sm.vertex_group = vg.name; sm.factor = 0.5; sm.iterations = 4
    return int(ativo.sum()), float(-d.min())
