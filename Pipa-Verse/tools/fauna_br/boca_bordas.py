import bpy, bmesh
g = bpy.data.objects["Onca"]; bm = bmesh.new(); bm.from_mesh(g.data); bm.verts.ensure_lookup_table()
bord = set(e.index for e in bm.edges if e.is_boundary); bm.edges.ensure_lookup_table()
vis = set(); laços = []
for ei in bord:
    if ei in vis: continue
    pilha = [ei]; vs = set(); n = 0
    while pilha:
        e = bm.edges[pilha.pop()]
        if e.index in vis: continue
        vis.add(e.index); n += 1
        for v in e.verts:
            vs.add(v.index)
            for e2 in v.link_edges:
                if e2.index in bord and e2.index not in vis: pilha.append(e2.index)
    cs = [bm.verts[i].co for i in vs]
    laços.append((n, [round(min(c[k] for c in cs), 3) for k in range(3)], [round(max(c[k] for c in cs), 3) for k in range(3)]))
laços.sort(reverse=True)
for l in laços[:12]: print("laço", l[0], "arestas | mín", l[1], "máx", l[2])
# interior da boca: vértices atrás da linha da boca, dentro da cabeça?
inner = [v.co for v in bm.verts if -0.80 < v.co.y < -0.66 and 0.56 < v.co.z < 0.64 and abs(v.co.x - 0.0095) < 0.05]
print("vértices na região da boca:", len(inner)); bm.free()
