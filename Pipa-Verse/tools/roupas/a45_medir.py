import bpy, numpy as np
dg=bpy.context.evaluated_depsgraph_get()
for n in ('Corpo_F_6_pele','Corpo_F_3_pele','Corpo_F_7_roupa','Corpo_F_8_roupa','LT1_guide','LT2_guide','LB1_guide'):
    o=bpy.data.objects[n]; me=o.evaluated_get(dg).to_mesh()
    V=np.array([o.matrix_world@v.co for v in me.vertices]); o.evaluated_get(dg).to_mesh_clear()
    print(n,len(V),'min',V.min(0).round(3),'max',V.max(0).round(3))
    if n=='Corpo_F_6_pele' or n=='Corpo_F_3_pele':
        for z in np.arange(0.05,1.45,0.05):
            s=V[(abs(V[:,2]-z)<0.01)&(abs(V[:,0])<0.25)]
            if len(s): print('  z%.2f x[%.3f,%.3f] y[%.3f,%.3f] n%d'%(z,s[:,0].min(),s[:,0].max(),s[:,1].min(),s[:,1].max(),len(s)))
b=bpy.data.objects['Esq_F']
for bn in b.data.bones:
    if any(k in bn.name for k in ('Hips','Spine','Chest','Neck','Shoulder','UpLeg','Leg','Foot','Arm','ForeArm','Hand')) and 'Twist' not in bn.name:
        print(bn.name, [round(x,3) for x in (b.matrix_world@bn.head_local)])
