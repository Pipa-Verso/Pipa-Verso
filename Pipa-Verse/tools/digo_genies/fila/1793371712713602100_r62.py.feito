import bpy, numpy as np
C = np.array([v.co[:] for v in bpy.data.objects['Camiseta_Digo_M'].data.shape_keys.key_blocks['Digo'].data])
for z in np.arange(0.63, 0.96, 0.015):
    s = C[(np.abs(C[:, 2] - z) < 0.0075) & (np.abs(C[:, 0]) < 0.24)]
    if len(s): print(round(z, 3), 'x max', round(float(s[:, 0].max()), 3), 'x min', round(float(s[:, 0].min()), 3), 'n', len(s))
