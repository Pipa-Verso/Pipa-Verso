import bpy
print(bpy.data.filepath)
for c in bpy.data.collections: print('COL', c.name, len(c.objects), [o.name for o in c.objects][:8])
for o in bpy.data.objects:
    if o.name.startswith('Ref') or 'guide' in o.name or o.name.startswith('Corpo_F'):
        z=[(o.matrix_world @ v.co) for v in o.data.vertices] if o.type=='MESH' else []
        if z: print(o.name, o.get('papel'), 'x', round(min(p.x for p in z),3), round(max(p.x for p in z),3), 'z', round(min(p.z for p in z),3), round(max(p.z for p in z),3))
a=bpy.data.objects.get('Esq_F')
if a:
    for b in a.data.bones:
        if any(k in b.name for k in ('Arm','Hand','Neck','Spine','Hips','UpLeg','Leg','Foot','Shoulder')):
            h=a.matrix_world @ b.head_local; print('B', b.name, tuple(round(c,3) for c in h))
