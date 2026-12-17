import bpy, numpy as np
a = bpy.data.objects['Esq_Digo_genies']
for b in a.data.bones:
    if 'Arm' in b.name or 'Shoulder' in b.name or 'Hand' == b.name[-4:]: print(b.name, np.round(a.matrix_world @ b.head_local, 3), np.round(a.matrix_world @ b.tail_local, 3))
o = bpy.data.objects['Camiseta_Digo_M']; C = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])
vals = np.array([x.value for x in o.data.attributes['peca'].data])
vs = sorted({i for p in o.data.polygons if vals[p.index] == 11 for i in p.vertices}); Q = C[vs]; L = Q[Q[:, 0] > 0]
print('punho esq centro', L.mean(0).round(3), 'raio medio', np.linalg.norm(L - L.mean(0), axis=1).mean().round(3))
S = np.array([v.co[:] for v in bpy.data.objects['Digo_genies_6_pele'].data.shape_keys.key_blocks['Digo'].data])
A = S[(S[:, 0] > 0.21) & (S[:, 0] < 0.34) & (S[:, 2] > 0.85)]; print('braço pele n', len(A), A.mean(0).round(3), A[:, 2].min().round(3), A[:, 2].max().round(3))
