import bpy, numpy as np
o = bpy.data.objects['A10_Saia_plissada_preto']; me = o.data
at = me.attributes['peca'].data
V = np.array([v.co for v in me.vertices])
for t in (3, 0):
    idx = sorted({i for p in me.polygons if at[p.index].value == t for i in p.vertices})
    P = V[idx]; fr = P[(np.abs(P[:, 0]) < 0.01) & (P[:, 1] < 0)]
    print('tag', t, 'z', P[:, 2].min().round(4), P[:, 2].max().round(4), 'frente (y,z):', sorted([(round(float(a), 4), round(float(b), 4)) for a, b in fr[:, 1:]], key=lambda q: -q[1])[:6])
print('mundo', [round(x, 3) for x in o.matrix_world.translation], o.location[:], o.scale[:])
