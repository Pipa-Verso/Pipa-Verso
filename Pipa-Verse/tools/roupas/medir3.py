import bpy, bmesh, numpy as np
o = bpy.data.objects['LT2_guide']
bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
bd = [e for e in bm.edges if e.is_boundary]
# laços de borda
vis=set(); lacos=[]
adj={}
for e in bd:
    for v in e.verts: adj.setdefault(v.index,[]).append(e.other_vert(v).index)
for s in adj:
    if s in vis: continue
    l=[s]; vis.add(s); cur=s
    while True:
        nx=[n for n in adj[cur] if n not in vis]
        if not nx: break
        cur=nx[0]; vis.add(cur); l.append(cur)
    lacos.append(l)
co=np.array([v.co for v in bm.verts])
for l in lacos:
    P=co[l]; print('laço', len(l), 'centro', P.mean(0).round(3), 'min', P.min(0).round(3), 'max', P.max(0).round(3))
arm = bpy.data.objects['Esq_F']
for b in arm.data.bones:
    if any(k in b.name for k in ('Arm','Shoulder','Spine','Hips','Neck','Head','Leg','UpLeg','Foot','Chest','Hand')) and 'Bind' not in b.name or b.name in ('Hips',):
        print(b.name, tuple(round(x,3) for x in arm.matrix_world @ b.head_local), b.parent.name if b.parent else '-')
