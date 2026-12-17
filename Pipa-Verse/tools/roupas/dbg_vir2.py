import bpy, bmesh
for n in ('Calca_gari', 'Calca_policial'):
    me = bpy.data.objects[n].data; bm = bmesh.new(); bm.from_mesh(me)
    meio = [v for v in bm.verts if abs(v.co.x) < 0.003 and v.co.z < 0.66]
    print('V2', n, 'verts no meio abaixo de 0,66:', len(meio), 'z', sorted(round(v.co.z, 3) for v in meio)[:8], '...', sorted(round(v.co.z,3) for v in meio)[-3:])
    # componentes abaixo de 0.66
    sub = {v for v in bm.verts if v.co.z < 0.66}; vis = set(); comps = []
    for s in sub:
        if s in vis: continue
        pilha = [s]; vis.add(s); c = []
        while pilha:
            v = pilha.pop(); c.append(v)
            for e in v.link_edges:
                w = e.other_vert(v)
                if w in sub and w not in vis: vis.add(w); pilha.append(w)
        comps.append(c)
    comps.sort(key=len, reverse=True)
    print('V2', n, 'componentes', [(len(c), round(min(v.co.x for v in c), 3), round(max(v.co.x for v in c), 3)) for c in comps[:6]])
    lig = [e for e in bm.edges if e.verts[0].co.z < 0.66 and (e.verts[0].co.x > 0.002) != (e.verts[1].co.x > 0.002) and abs(e.verts[0].co.x - e.verts[1].co.x) > 0]
    print('V2', n, 'arestas cruzando x=0.002 abaixo de 0.66', len(lig), sorted(round(e.verts[0].co.z, 3) for e in lig)[:5])
