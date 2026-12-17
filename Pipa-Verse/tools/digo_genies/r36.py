import bpy, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
o = bpy.data.objects['Camiseta_Digo_M']; kb = o.data.shape_keys.key_blocks
F = np.array([v.co[:] for v in kb['Digo'].data])
v8 = r"D:/Pipa Verse/Pipa-Verse/Avatar/Digo_Genies_v8_roupas_2026-10-30.blend"
with bpy.data.libraries.load(v8) as (a, b): b.objects = ['Camiseta_Digo_M']
o0 = b.objects[0]; A0 = np.array([x.co[:] for x in o0.data.shape_keys.key_blocks['Digo'].data]); m0 = o0.data; bpy.data.objects.remove(o0); bpy.data.meshes.remove(m0)
E = np.array([e.vertices[:] for e in o.data.edges]); l0 = np.linalg.norm(A0[E[:, 0]] - A0[E[:, 1]], axis=1); l1 = np.linalg.norm(F[E[:, 0]] - F[E[:, 1]], axis=1)
ruim = (l1 / np.maximum(l0, 1e-6) > 1.35) & (l1 - l0 > 0.004)
print('esticao ruim (>1,35x e >4 mm):', int(ruim.sum()), 'de', len(E), 'pior mm', round(float((l1 - l0).max()) * 1000, 1))
pe = bpy.data.objects['Digo_genies_6_pele']; mp = pe.data; mp.calc_loop_triangles(); S = np.array([v.co[:] for v in mp.shape_keys.key_blocks['Digo'].data])
bv = BVHTree.FromPolygons([Vector(p) for p in S], [tuple(t.vertices) for t in mp.loop_triangles])
den = 0
for p in F:
    loc, nor, _, d = bv.find_nearest(Vector(p))
    if loc is not None and d < 0.03 and (Vector(p) - loc).dot(nor) < 0: den += 1
print('pontos da camiseta dentro da pele:', den)
M = (F[E[ruim, 0]] + F[E[ruim, 1]]) / 2
vals = np.array([x.value for x in o.data.attributes['peca'].data]); te = {}
for p in o.data.polygons:
    for k in p.edge_keys: te[k] = vals[p.index]
tags = [te.get(tuple(sorted(e)), -1) for e in E[ruim]]
print('onde (x,z) e peça:'); 
for m_, t_, d_ in sorted(zip(M.round(3).tolist(), tags, ((l1 - l0)[ruim] * 1000).round(1).tolist()), key=lambda r: -r[2])[:20]: print(m_, 'peça', t_, d_, 'mm')
