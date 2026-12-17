import bpy, numpy as np
for n in ('LT1_guide', 'LT2_guide', 'LB1_guide', 'Ref_camisa_social_F_0_roupa'):
    o = bpy.data.objects.get(n)
    if not o: print('G', n, 'não existe'); continue
    v = np.array([o.matrix_world @ x.co for x in o.data.vertices]); print('G', n, len(v), v.min(0).round(3), v.max(0).round(3))
a = bpy.data.objects['Esq_F']
for b in ('LeftArmTwist1Bind', 'LeftForeArmTwist1Bind', 'LeftHandBind'): print('G osso', b, tuple(round(x, 3) for x in a.data.bones[b].head_local))
print('G guias', [o.name for o in bpy.data.objects if 'guide' in o.name.lower()])
