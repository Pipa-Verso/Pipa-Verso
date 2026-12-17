import bpy, bmesh
for n in ('Camisa_policial', 'Calca_policial', 'Bone_policial'):
    o = bpy.data.objects[n]; bm = bmesh.new(); bm.from_mesh(o.data); lay = bm.faces.layers.int.get('peca')
    m = sorted([e for e in bm.edges if e.calc_length() > 0.05], key=lambda e: -e.calc_length())
    print(n, 'arestas > 5 cm:', len(m))
    for e in m[:6]: print('  ', round(e.calc_length(), 3), [tuple(round(c, 3) for c in v.co) for v in e.verts], [f[lay] for f in e.link_faces])
