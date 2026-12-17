import bpy, numpy as np
from mathutils.bvhtree import BVHTree
from mathutils import Vector
def chave(o, k):
    kb = o.data.shape_keys.key_blocks[k]; return np.array([v.co[:] for v in kb.data])
def bvh(objs, k):
    vs, ts = [], []
    for o in objs:
        P = chave(o, k); o.data.calc_loop_triangles(); b = len(vs); vs += [Vector(p) for p in P]; ts += [tuple(b + i for i in t.vertices) for t in o.data.loop_triangles]
    return BVHTree.FromPolygons(vs, ts)
pele = [bpy.data.objects[n] for n in ('Digo_genies_3_pele', 'Digo_genies_6_pele')]
print([kb.name for kb in pele[1].data.shape_keys.key_blocks])
for kk, kc in (('Base', 'Base'), ('Digo', 'Digo')):
    B = bvh(pele, kk)
    for o in bpy.data.collections['Digo_roupas'].objects:
        C = chave(o, kc); fora = []
        for p in C:
            loc, nor, i, d = B.find_nearest(Vector(p)); fora.append(d if (Vector(p) - loc).dot(nor) >= 0 else -d)
        fora = np.array(fora); den = fora < -0.0005
        reg = {}
        for z0, z1 in ((0, 0.25), (0.25, 0.5), (0.5, 0.8), (0.8, 1.05), (1.05, 1.3)):
            m = (C[:, 2] >= z0) & (C[:, 2] < z1)
            if m.any(): reg[f'{z0}-{z1}'] = (int((den & m).sum()), int(m.sum()), round(float(-fora[m].min()) * 1000, 1))
        bx = np.abs(C[:, 0]) > 0.2
        print(kk, o.name, 'dentro', int(den.sum()), '/', len(C), reg, 'braco', int((den & bx).sum()), '/', int(bx.sum()))
