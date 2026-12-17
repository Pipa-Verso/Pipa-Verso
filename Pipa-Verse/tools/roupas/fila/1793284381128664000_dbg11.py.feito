import bpy, bmesh
for n in ('Camisa_gari', 'Calca_gari', 'Bone_gari'):
    o = bpy.data.objects[n]; bm = bmesh.new(); bm.from_mesh(o.data); lay = bm.faces.layers.int.get('peca')
    m = [e for e in bm.edges if e.calc_length() > 0.06]
    print(n, len(bm.verts), 'arestas > 6 cm:', len(m))
    for e in sorted(m, key=lambda e: -e.calc_length())[:5]:
        print('  ', round(e.calc_length(), 3), [tuple(round(c, 3) for c in v.co) for v in e.verts], [f[lay] for f in e.link_faces])
