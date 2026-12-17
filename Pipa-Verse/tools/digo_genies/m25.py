import bpy, numpy as np
ob = bpy.data.objects['Digo_cabeca']; me = ob.data
P = np.array([v.co[:] for v in (me.shape_keys.key_blocks['Basis'].data if me.shape_keys else me.vertices)])
for z in np.arange(1.24, 1.42, 0.01):
    s = P[(np.abs(P[:, 2] - z) < 0.003) & (np.abs(P[:, 0]) < 0.006)]
    w = P[(np.abs(P[:, 2] - z) < 0.003) & (P[:, 1] < -0.09)]
    if len(s): print(f'z {z:.2f}: frente y {s[:,1].min():.4f} | largura nariz (y<-0.09) {np.ptp(w[:,0]) if len(w)>1 else 0:.3f}')
