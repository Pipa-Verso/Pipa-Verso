import bpy, numpy as np
o = bpy.data.objects['Camiseta_Digo_M']; me = o.data
F = np.array([v.co[:] for v in me.shape_keys.key_blocks['Digo'].data])
v8 = r"D:/Pipa Verse/Pipa-Verse/Avatar/Digo_Genies_v8_roupas_2026-10-30.blend"
with bpy.data.libraries.load(v8) as (a, b): b.objects = ['Camiseta_Digo_M']
o0 = b.objects[0]; A = np.array([x.co[:] for x in o0.data.shape_keys.key_blocks['Digo'].data]); m0 = o0.data; bpy.data.objects.remove(o0); bpy.data.meshes.remove(m0)
me.calc_loop_triangles(); T = np.array([t.vertices[:] for t in me.loop_triangles])
def nrm(P):
    n = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
d = (nrm(A) * nrm(F)).sum(1); vir = np.where(d < 0)[0]
print('triângulos virados', len(vir), 'de', len(T))
for i in vir[:20]: print(np.round(F[T[i]].mean(0), 3).tolist(), round(float(d[i]), 2))
