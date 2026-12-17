import bpy, numpy as np
o = bpy.data.objects['Bermuda_Digo']; P = np.array([v.co[:] for v in o.data.vertices])
print('min', P.min(0).round(3), 'max', P.max(0).round(3))
for z in np.linspace(P[:, 2].min() + 0.01, P[:, 2].max() - 0.01, 6):
    s = P[(abs(P[:, 2] - z) < 0.01) & (P[:, 0] > 0)]
    if len(s): print(round(z, 3), 'x', s[:, 0].min().round(3), s[:, 0].max().round(3), 'y', s[:, 1].min().round(3), s[:, 1].max().round(3))
