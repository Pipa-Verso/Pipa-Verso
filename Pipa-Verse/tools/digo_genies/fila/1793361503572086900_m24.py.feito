import bpy, numpy as np, math
ob = bpy.data.objects['Digo_cabeca']; me = ob.data
P = np.array([v.co[:] for v in me.vertices])
glob = set(v.index for v in me.vertices if any(ob.vertex_groups[g.group].name == 'FaceBind' and g.weight > 0.999 for g in v.groups) and False)
c = np.array([0.0468, -0.0496, 1.3456]); r = 0.0231
Q = P - c; dist = np.linalg.norm(Q, axis=1); elev = np.degrees(np.arctan2(Q[:, 2], -Q[:, 1])); azim = np.degrees(np.arctan2(Q[:, 0], -Q[:, 1]))
m = (dist < r * 1.5) & (Q[:, 1] < -r * 0.35) & (np.abs(elev) < 12) & (azim > 5) & (azim < 45)
print('vértices no meio da abertura (lado de fora):', m.sum())
idx = np.where(m)[0][:15]
for i in idx: print(i, 'dist/r', round(dist[i] / r, 3), 'elev', round(elev[i], 1), 'azim', round(azim[i], 1))
print('total vértices', len(P))
