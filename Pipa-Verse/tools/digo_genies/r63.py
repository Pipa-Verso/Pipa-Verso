import bpy, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
def bvh(o):
    me = o.data; me.calc_loop_triangles(); P = np.array([v.co[:] for v in me.shape_keys.key_blocks['Digo'].data])
    return BVHTree.FromPolygons([Vector(p) for p in P], [tuple(t.vertices) for t in me.loop_triangles]), P, me
bc, C, mc = bvh(bpy.data.objects['Camiseta_Digo_M']); bp, S, ms = bvh(bpy.data.objects['Digo_genies_6_pele'])
NS = np.zeros_like(S)
for t in ms.loop_triangles:
    a, b, c = S[list(t.vertices)]; NS[list(t.vertices)] += np.cross(b - a, c - a)
NS /= np.maximum(np.linalg.norm(NS, axis=1, keepdims=True), 1e-12)
ruins = []
for i in np.where((S[:, 2] > 0.66) & (S[:, 2] < 1.16))[0]:
    p = Vector(S[i]); n = Vector(NS[i]); h = bc.ray_cast(p - n * 0.004, n, 0.04)
    if h[0] is not None and (h[0] - p).dot(n) < 0.002: ruins.append((round((h[0] - p).dot(n) * 1000, 1), np.round(S[i], 3).tolist()))
print('pele a menos de 2 mm da camiseta (ou por fora):', len(ruins), ruins[:8])
