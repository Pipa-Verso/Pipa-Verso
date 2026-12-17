import bpy, numpy as np
o = bpy.data.objects['Corpo_F_6_pele']; v = np.array([o.matrix_world @ x.co for x in o.data.vertices]); p = v[(v[:, 0] > 0) & (v[:, 2] < 0.10)]
print('PE zmin', p[:, 2].min().round(4))
for y in np.arange(-0.13, -0.02, 0.01):
    s = p[np.abs(p[:, 1] - y) < 0.006]
    if len(s): print('PE y=%.2f x %.3f..%.3f z %.3f..%.3f' % (y, s[:, 0].min(), s[:, 0].max(), s[:, 2].min(), s[:, 2].max()))
s = bpy.data.objects['Tenis_T5']; w = np.array([s.matrix_world @ x.co for x in s.data.vertices]); q = w[w[:, 0] > 0]
print('SOLA', q.min(0).round(3), q.max(0).round(3))
