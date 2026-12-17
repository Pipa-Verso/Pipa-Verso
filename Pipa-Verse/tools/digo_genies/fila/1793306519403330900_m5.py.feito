import bpy, numpy as np
for n in ['Digo_genies_7_roupa', 'Digo_genies_6_pele', 'Digo_genies_8_roupa']:
    o = bpy.data.objects[n]; kb = o.data.shape_keys.key_blocks
    A = np.array([v.co[:] for v in kb['Digo'].data]); B = np.array([v.co[:] for v in kb['Base'].data])
    E = np.array([e.vertices[:] for e in o.data.edges]); q = np.linalg.norm(A[E[:,0]]-A[E[:,1]],axis=1)/np.maximum(np.linalg.norm(B[E[:,0]]-B[E[:,1]],axis=1),1e-6)
    for i in list(np.argsort(q)[-4:]) + list(np.argsort(q)[:3]):
        print(n, round(q[i],2), B[E[i,0]].round(3), B[E[i,1]].round(3), 'comp base mm', round(np.linalg.norm(B[E[i,0]]-B[E[i,1]])*1000,2))
