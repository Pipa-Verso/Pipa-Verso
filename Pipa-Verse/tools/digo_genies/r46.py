import bpy, numpy as np
C = np.array([v.co[:] for v in bpy.data.objects['Camiseta_Digo_M'].data.shape_keys.key_blocks['Digo'].data])
B = np.array([v.co[:] for v in bpy.data.objects['Bermuda_Digo_M'].data.shape_keys.key_blocks['Digo'].data])
for z in np.arange(0.63, 0.86, 0.01):
    s = C[(np.abs(C[:, 2] - z) < 0.005) & (np.abs(C[:, 0]) < 0.25)]; b = B[np.abs(B[:, 2] - z) < 0.005]
    print(round(z, 2), 'camiseta x max', round(float(s[:, 0].max()), 3) if len(s) else '-', 'x min', round(float(s[:, 0].min()), 3) if len(s) else '-', '| bermuda x max', round(float(b[:, 0].max()), 3) if len(b) else '-')
