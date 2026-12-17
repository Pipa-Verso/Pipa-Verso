import bpy, numpy as np
o = bpy.data.objects['A9_Calca_azul']; P = np.array([v.co[:] for v in o.data.vertices])
for z in (0.70, 0.60, 0.50, 0.43, 0.35, 0.25, 0.18, 0.13, 0.10):
    m = (abs(P[:,2]-z) < 0.004) & (P[:,0] > 0)
    q = P[m]
    if len(q): print(z, 'x', round(q[:,0].min(),3), round(q[:,0].max(),3), 'larg', round(q[:,0].max()-q[:,0].min(),3), 'y', round(q[:,1].min(),3), round(q[:,1].max(),3))
