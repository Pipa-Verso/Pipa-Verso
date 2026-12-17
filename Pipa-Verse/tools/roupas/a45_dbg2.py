import bpy, sys, bmesh; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa
o = bpy.data.objects['A7_Calca_Vermelha']; bm = bmesh.new(); bm.from_mesh(o.data)
for l in camisa.lacos_borda(bm):
    zs = [v.co.z for v in l]
    if max(zs) < 0.3:
        curtas = sum(1 for i in range(len(l)) if (l[i].co - l[i-1].co).length < 0.0008)
        print('laço barra', len(l), 'z %.3f-%.3f' % (min(zs), max(zs)), 'arestas < 0,8 mm:', curtas)
nm = [v for v in bm.verts if v.co.z < 0.15 and v.is_boundary and sum(1 for e in v.link_edges if e.is_boundary) != 2]
print('vértices de borda não-manifold perto da barra:', len(nm), [tuple(round(c, 3) for c in v.co) for v in nm[:6]])
import collections
corpo = camisa.corpo_bvh()
for n in ('A5_Top_Xadrez', 'A4_Luvas_Pretas'):
    ob = bpy.data.objects[n]; bm2 = bmesh.new(); bm2.from_mesh(ob.data); lay = bm2.faces.layers.int.get('peca')
    c = collections.Counter()
    for v in bm2.verts:
        h = corpo.find_nearest(v.co); d = (v.co - h[0]).dot(h[1])
        if d < 0: c[(tuple(sorted({f[lay] for f in v.link_faces})), round(v.co.x, 2), round(v.co.y, 2), round(v.co.z, 2))] += 1
    print(n, sorted(c.items(), key=lambda kv: -kv[1])[:14])
