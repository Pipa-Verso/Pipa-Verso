import bpy, bmesh
g = bpy.data.objects["Gato"]; n0 = len(g.data.vertices)
bm = bmesh.new(); bm.from_mesh(g.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0003)
ilhas = 0; vis = set()
for v in bm.verts:
    if v.index in vis: continue
    ilhas += 1; pilha = [v]
    while pilha:
        a = pilha.pop()
        if a.index in vis: continue
        vis.add(a.index); pilha += [e.other_vert(a) for e in a.link_edges]
bm.to_mesh(g.data); bm.free(); g.data.update()
print("vértices", n0, "->", len(g.data.vertices), "| partes soltas agora", ilhas)
