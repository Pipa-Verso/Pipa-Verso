import bpy, numpy as np
f = bpy.data.objects['Corpo_F_6_pele']; m = bpy.data.objects['Corpo_M_6_pele']
a = np.array([v.co[:] for v in f.data.vertices]); b = np.array([v.co[:] for v in m.data.vertices])
print('locF', tuple(f.location), 'locM', tuple(m.location), 'matM', [tuple(round(x,3) for x in r) for r in m.matrix_world])
d = np.linalg.norm(b - a, axis=1); print('dif corpo F->M local: med', d.mean(), 'max', d.max())
i = d.argmax(); print('onde max', a[i], b[i])
for n in ('Camisa_policial', 'Camisa_gari'):
    o = bpy.data.objects[n]; v = np.array([x.co[:] for x in o.data.vertices]); print(n, tuple(o.location), v.min(0).round(3), v.max(0).round(3))
r = bpy.data.objects['Ref_camisa_social_F_0_roupa']; print('ref grupos', [g.name for g in r.vertex_groups])
r = bpy.data.objects['Ref_calca_social_F_0_roupa']; print('ref calca', [g.name for g in r.vertex_groups])
r = bpy.data.objects['Ref_bone_F_0_roupa']; print('ref bone', [g.name for g in r.vertex_groups])
print('pele6', [g.name for g in f.vertex_groups][:80])
