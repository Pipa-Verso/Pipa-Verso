import bpy, numpy as np
from mathutils import Vector
a = bpy.data.objects['Esq_F']
for b in a.data.bones:
    if any(k in b.name for k in ('Spine','Neck','Head','Hips','UpLeg','LeftLeg','LeftFoot','LeftArm','LeftShoulder','LeftForeArm','LeftHand')) and 'Twist' not in b.name or b.name in ('LeftArmTwist1Bind',):
        print(b.name, tuple(round(c,3) for c in (a.matrix_world @ b.head_local)))
for n in ('Corpo_F_6_pele','Corpo_F_3_pele','LB1_guide','LT1_guide','LT2_guide'):
    o = bpy.data.objects[n]; V = np.array([o.matrix_world @ v.co for v in o.data.vertices])
    print(n, len(V), V.min(0).round(3), V.max(0).round(3))
o = bpy.data.objects['Corpo_F_6_pele']; V = np.array([o.matrix_world @ v.co for v in o.data.vertices])
for z in np.arange(0.40, 1.30, 0.02):
    s = V[np.abs(V[:,2]-z) < 0.006]
    if len(s)==0: continue
    t = s[np.abs(s[:,0]) < 0.20]
    print(round(z,2), 'n', len(s), 'x', s[:,0].min().round(3), s[:,0].max().round(3), '| tronco x<.2: y', t[:,1].min().round(3) if len(t) else '-', t[:,1].max().round(3) if len(t) else '-', 'xmax', np.abs(t[:,0]).max().round(3) if len(t) else '-')
