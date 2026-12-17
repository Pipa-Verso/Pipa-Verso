import bpy, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
def k(o): return np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])
c = bpy.data.objects['Camiseta_Digo_M']; b = bpy.data.objects['Bermuda_Digo_M']
C = k(c); B = k(b); c.data.calc_loop_triangles(); b.data.calc_loop_triangles()
bc = BVHTree.FromPolygons([Vector(p) for p in C], [tuple(t.vertices) for t in c.data.loop_triangles])
bb = BVHTree.FromPolygons([Vector(p) for p in B], [tuple(t.vertices) for t in b.data.loop_triangles])
print('camiseta z min', C[:, 2].min().round(3), 'bermuda z max', B[:, 2].max().round(3))
cy = float(np.median(C[C[:, 2] < 0.72, 1]))
fora = 0; dentro = []
for z in np.arange(0.63, 0.85, 0.01):
    piores = []
    for a in np.linspace(-np.pi, np.pi, 90, endpoint=False):
        d = Vector((np.cos(a), np.sin(a), 0)); o = Vector((0, cy, z))
        def ultima(bvh):
            q = o; r = 0.0
            for _ in range(8):
                loc = bvh.ray_cast(q, d, 0.5)[0]
                if loc is None: break
                r = (loc - o).length; q = loc + d * 1e-4
            return r
        rc, rb = ultima(bc), ultima(bb)
        if rc > 0 and rb > 0: piores.append(rb - rc)
    piores = np.array(piores); print(round(z, 2), 'bermuda por fora da camiseta em', int((piores > 0).sum()), '/90 ângulos, max', round(float(piores.max()) * 1000, 1) if len(piores) else '-', 'mm')
