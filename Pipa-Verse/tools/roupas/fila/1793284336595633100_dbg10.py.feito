import bpy, bmesh
o = bpy.data.objects['Camisa_gari']; bm = bmesh.new(); bm.from_mesh(o.data); lay = bm.faces.layers.int.get('peca')
longas = sorted(bm.edges, key=lambda e: -e.calc_length())[:8]
for e in longas:
    print(round(e.calc_length(), 3), [tuple(round(c, 3) for c in v.co) for v in e.verts], [f[lay] for f in e.link_faces])
