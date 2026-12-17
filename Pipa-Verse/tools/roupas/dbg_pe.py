import bpy, numpy as np
o = bpy.data.objects['Corpo_F_6_pele']; v = np.array([o.matrix_world @ x.co for x in o.data.vertices]); p = v[(v[:, 2] < 0.13) & (v[:, 0] > 0)]
for y in np.arange(-0.18, 0.09, 0.02):
    s = p[np.abs(p[:, 1] - y) < 0.01]
    if len(s): print('PE y=%.2f x %.3f..%.3f  ztop %.3f  n %d' % (y, s[:, 0].min(), s[:, 0].max(), s[:, 2].max(), len(s)))
r = bpy.data.objects['Ref_tenis_F_0_roupa']; w = np.array([r.matrix_world @ x.co for x in r.data.vertices]); q = w[w[:, 0] > 0]
for y in np.arange(-0.20, 0.10, 0.02):
    s = q[np.abs(q[:, 1] - y) < 0.01]
    if len(s): print('RF y=%.2f x %.3f..%.3f  z %.3f..%.3f' % (y, s[:, 0].min(), s[:, 0].max(), s[:, 2].min(), s[:, 2].max()))
