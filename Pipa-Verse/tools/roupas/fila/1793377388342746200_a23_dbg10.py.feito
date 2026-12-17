import bpy, numpy as np
o = bpy.data.objects['A12_Ciclista_preto']; V = np.array([v.co for v in o.data.vertices])
N = np.array([v.normal for v in o.data.vertices])
for z in np.arange(0.62, 0.80, 0.02):
    s = V[(np.abs(V[:, 2] - z) < 0.005) & (V[:, 1] < 0.03)]
    m = s[np.abs(s[:, 0]) < 0.012]; c = s[np.abs(np.abs(s[:, 0]) - 0.05) < 0.008]
    print(round(z, 2), 'meio y', m[:, 1].min().round(4) if len(m) else '-', 'coxa y', c[:, 1].min().round(4) if len(c) else '-', 'n', len(m), len(c))
c = bpy.data.objects['Corpo_F_6_pele']; W = np.array([c.matrix_world @ v.co for v in c.data.vertices])
for z in np.arange(0.62, 0.80, 0.02):
    s = W[(np.abs(W[:, 2] - z) < 0.01) & (W[:, 1] < 0.03) & (np.abs(W[:, 0]) < 0.10)]
    print('pele', round(z, 2), sorted([(round(float(a), 3), round(float(b), 3)) for a, b in s[:, :2]])[:12])
