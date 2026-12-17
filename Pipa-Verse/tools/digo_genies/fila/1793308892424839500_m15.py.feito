import bpy, bmesh, numpy as np
o = bpy.data.objects['Digo_genies_6_pele']
P = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])
bm = bmesh.new(); bm.from_mesh(o.data)
b = [e for e in bm.edges if e.is_boundary]
zs = [(min(P[v.index][2] for v in e.verts), max(P[v.index][2] for v in e.verts)) for e in b]
alto = [e for e, z in zip(b, zs) if z[0] > 1.0]
vs = {v.index for e in alto for v in e.verts}
q = P[list(vs)]
print('bordas abertas do corpo:', len(b), '| no pescoço:', len(alto), 'arestas', len(vs), 'vértices; z', q[:,2].min().round(3), q[:,2].max().round(3), 'x', q[:,0].min().round(3), q[:,0].max().round(3), 'y', q[:,1].min().round(3), q[:,1].max().round(3))
