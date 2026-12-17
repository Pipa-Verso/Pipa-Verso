import bpy, numpy as np, sys
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import bone_digo as BD
cab = bpy.data.objects['Digo_cabeca']; dg = bpy.context.evaluated_depsgraph_get(); ce = cab.evaluated_get(dg); me = ce.to_mesh()
H = np.array([cab.matrix_world @ v.co for v in me.vertices]); ce.to_mesh_clear()
g = bpy.data.objects['Digo_genies_3_pele']; G = np.array([v.co[:] for v in g.data.shape_keys.key_blocks['Digo'].data])
cg, eg = BD._cranio(G); cd, ed = BD._cranio(H); centro = Vector((cd[0], cd[1], cd[2] - 0.09))
o = bpy.data.objects['Bone_N3_Digo_M']; mo = o.data; mo.calc_loop_triangles()
C = np.array([v.co[:] for v in mo.shape_keys.key_blocks['Digo'].data]); TC = [tuple(t.vertices) for t in mo.loop_triangles]
bvc = BVHTree.FromPolygons([Vector(p) for p in C], TC)
for P in ((-0.049, -0.041, 1.445), (0.053, -0.041, 1.444)):
    hi = int(np.argmin(np.linalg.norm(H - np.array(P), axis=1))); print('vértice da cabeça mais perto', hi, round(float(np.linalg.norm(H[hi] - np.array(P))) * 1000, 1), 'mm')
    p = Vector(H[hi]); d = (p - centro).normalized(); hit = bvc.ray_cast(p - d * 0.006, d, 0.05)
    print(hi, 'H', np.round(H[hi], 3), 'zmin boné', round(float(np.percentile(C[:, 2], 2)), 3), 'hit', hit[0] and np.round(hit[0][:], 3), 'dist', hit[0] and round((hit[0] - p).dot(d) * 1000, 2), 'tri', hit[2])
print('matriz cabeca', [list(map(lambda x: round(x, 3), r)) for r in cab.matrix_world])
