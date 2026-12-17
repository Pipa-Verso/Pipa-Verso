import bpy, bmesh, numpy as np
ob = bpy.data.objects['Digo_cabeca']; bm = bmesh.new(); bm.from_mesh(ob.data); bm.verts.ensure_lookup_table()
vistos = set(); ilhas = []
for v in bm.verts:
    if v in vistos: continue
    pilha = [v]; il = []; vistos.add(v)
    while pilha:
        a = pilha.pop(); il.append(a)
        for e in a.link_edges:
            b = e.other_vert(a)
            if b not in vistos: vistos.add(b); pilha.append(b)
    ilhas.append(il)
print('ilhas', len(ilhas))
for il in sorted(ilhas, key=len, reverse=True)[:12]:
    q = np.array([v.co[:] for v in il]); print(len(il), 'centro', q.mean(0).round(3), 'tam', np.ptp(q, 0).round(3))
# perto dos olhos
for il in ilhas:
    q = np.array([v.co[:] for v in il]); c = q.mean(0)
    if abs(abs(c[0]) - 0.05) < 0.03 and abs(c[2] - 1.35) < 0.03 and len(il) < 20000: print('perto do olho:', len(il), c.round(3), np.ptp(q, 0).round(3))
