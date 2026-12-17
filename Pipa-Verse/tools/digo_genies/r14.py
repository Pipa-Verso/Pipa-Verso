import bpy, numpy as np
cab = bpy.data.objects['Digo_cabeca']; T = np.array([cab.matrix_world @ v.co for v in cab.data.vertices]); T = T[T[:, 2] < 1.24]
cx, cy = T[:, 0].mean(), T[:, 1].mean(); print('eixo', round(cx, 4), round(cy, 4))
for z in np.arange(1.12, 1.24, 0.01):
    s = T[abs(T[:, 2] - z) < 0.003]; r = np.hypot(s[:, 0] - cx, s[:, 1] - cy)
    print(round(z, 2), 'tubo r', round(r.min(), 3), round(r.max(), 3), 'larg x', round(s[:, 0].min(), 3), round(s[:, 0].max(), 3), 'y', round(s[:, 1].min(), 3), round(s[:, 1].max(), 3))
o = bpy.data.objects['Camiseta_Digo_M']; C = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])
gola = C[C[:, 2] > 1.10]; print('camiseta zmax', round(C[:, 2].max(), 3))
for z in np.arange(1.10, 1.22, 0.01):
    s = gola[abs(gola[:, 2] - z) < 0.004]
    if len(s): r = np.hypot(s[:, 0] - cx, s[:, 1] - cy); print(round(z, 2), 'camisa r min', round(r.min(), 3), 'n', len(s))
