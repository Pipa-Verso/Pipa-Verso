import bpy, numpy as np
for n in ('Ref_calca_social_F_0_roupa', 'LB1_guide', 'LT1_guide'):
    o = bpy.data.objects[n]; co = np.array([o.matrix_world @ v.co for v in o.data.vertices])
    print(n, 'z', co[:,2].min().round(3), co[:,2].max().round(3))
o = bpy.data.objects['LT1_guide']; co = np.array([o.matrix_world @ v.co for v in o.data.vertices])
for z in (0.88, 0.85, 0.80, 0.70, 0.62, 0.55, 0.45, 0.35, 0.25, 0.15, 0.09):
    m = (abs(co[:,2]-z)<0.01) & (co[:,0]>0.0) & (abs(co[:,0])<0.25)
    if m.sum(): P = co[m]; print(z, 'x', P[:,0].min().round(3), P[:,0].max().round(3), 'y', P[:,1].min().round(3), P[:,1].max().round(3))
