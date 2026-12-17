import bpy, bmesh, numpy as np
o = bpy.data.objects['Camiseta_Digo_M']; bm = bmesh.new(); bm.from_mesh(o.data)
kb = o.data.shape_keys.key_blocks['Digo']
for v in bm.verts: v.co = kb.data[v.index].co
bm.verts.ensure_lookup_table()
feitos = set(); lacos = []
for e0 in bm.edges:
    if not e0.is_boundary or e0.index in feitos: continue
    laco = []; pilha = [e0]
    while pilha:
        e = pilha.pop()
        if e.index in feitos: continue
        feitos.add(e.index); laco.append(e)
        for v in e.verts:
            for e2 in v.link_edges:
                if e2.is_boundary and e2.index not in feitos: pilha.append(e2)
    comp = sum(e.calc_length() for e in laco); c = np.mean([np.array(v.co) for e in laco for v in e.verts], 0)
    lacos.append((round(comp, 3), len(laco), np.round(c, 3).tolist()))
lacos.sort(); print('laços de borda (comprimento m, arestas, centro):'); [print(l) for l in lacos]
area0 = [f for f in bm.faces if f.calc_area() < 1e-8]; print('faces degeneradas', len(area0))
