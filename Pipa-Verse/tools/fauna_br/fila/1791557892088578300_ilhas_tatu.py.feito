import bpy, bmesh
g = bpy.data.objects["Tatu"]; bm = bmesh.new(); bm.from_mesh(g.data); bm.verts.ensure_lookup_table()
vis = set(); ilhas = []
for v in bm.verts:
    if v.index in vis: continue
    pilha = [v]; ilha = []
    while pilha:
        a = pilha.pop()
        if a.index in vis: continue
        vis.add(a.index); ilha.append(a.index); pilha += [e.other_vert(a) for e in a.link_edges]
    ilhas.append(ilha)
ilhas.sort(key=len, reverse=True)
for il in ilhas[:12]:
    cs = [g.data.vertices[i].co for i in il]
    print(len(il), "vértices | x", round(min(c.x for c in cs),3), round(max(c.x for c in cs),3), "y", round(min(c.y for c in cs),3), round(max(c.y for c in cs),3), "z", round(min(c.z for c in cs),3), round(max(c.z for c in cs),3))
print("total ilhas", len(ilhas)); bm.free()
