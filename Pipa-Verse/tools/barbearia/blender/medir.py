# Medidas da capa x corpo/roupas/cadeira (BVH da malha real): vértice dentro (maioria de 3 raios, paridade) e folga em mm.
import bpy, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

DIRS = [Vector((0.0, 0.0, 1.0)), Vector((0.57, 0.57, 0.59)).normalized(), Vector((-0.6, 0.3, -0.74)).normalized()]


def bvh_de(objs, dg=None):
    dg = dg or bpy.context.evaluated_depsgraph_get(); V, F = [], []
    for o in objs:
        oe = o.evaluated_get(dg); me = oe.to_mesh(); b = len(V); mw = o.matrix_world
        V += [mw @ v.co for v in me.vertices]; F += [tuple(b + i for i in p.vertices) for p in me.polygons]
        oe.to_mesh_clear()
    return BVHTree.FromPolygons(V, F, epsilon=0.0)


def dentro(arv, p):
    votos = 0
    for d in DIRS:
        n, o = 0, p.copy()
        for _ in range(40):
            h = arv.ray_cast(o, d, 5.0)
            if h[0] is None: break
            n += 1; o = h[0] + d * 1e-5
        votos += n % 2
    return votos >= 2


def medir(pts, arvs):
    """pts: lista de Vector (mundo). arvs: {nome: BVH}. Devolve {nome: (n_dentro, folga_min_mm, ids_dentro)}."""
    out = {}
    for nome, arv in arvs.items():
        ids, fol = [], 1e9
        for i, p in enumerate(pts):
            f = arv.find_nearest(p)
            if f[0] is None: continue
            d = (f[0] - p).length
            lado = (p - f[0]).dot(f[1])
            if dentro(arv, p) or (d < 0.02 and lado < 0): ids.append(i); continue
            fol = min(fol, d)
        out[nome] = (len(ids), fol * 1000, ids)
    return out
