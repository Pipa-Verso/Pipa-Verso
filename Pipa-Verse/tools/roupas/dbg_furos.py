import bpy, bmesh, sys; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa
for n in ('Moletom_M2_base', 'Moletom_M1_base', 'Moletom_M4_base'):
    o = bpy.data.objects[n]; bm = bmesh.new(); bm.from_mesh(o.data)
    ls = camisa.lacos_borda(bm)
    print('FUR', n, [(len(l), tuple(round(c, 3) for c in l[0].co)) for l in sorted(ls, key=len)][:12])
    nm = [e for e in bm.edges if len(e.link_faces) > 2]
    print('FUR', n, 'arestas >2 faces', len(nm), [tuple(round(c, 3) for c in e.verts[0].co) for e in nm[:5]])
