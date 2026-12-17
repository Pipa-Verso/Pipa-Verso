# ilhas (partes soltas) candidatas a roda: centro baixo, de lado, até 1,2 m de diâmetro
import bpy, bmesh, collections
from mathutils import Vector
def ilhas(o):
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); vis = set(); out = []
    for v in bm.verts:
        if v.index in vis: continue
        pilha = [v]; vis.add(v.index); cs = []
        while pilha:
            a = pilha.pop(); cs.append(a.co.copy())
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in vis: vis.add(b.index); pilha.append(b)
        mn = Vector([min(c[k] for c in cs) for k in range(3)]); mx = Vector([max(c[k] for c in cs) for k in range(3)])
        out.append(((mn + mx) / 2, mx - mn, len(cs)))
    bm.free(); return out
for nome, x0 in (("Fusca", 0.0), ("Kia", 16.0), ("Onibus", 26.0)):
    print("=====", nome)
    for o in bpy.data.collections[nome].all_objects:
        r = [(c, t, n) for c, t, n in ilhas(o) if c.z < 0.8 and max(t.y, t.z) < 1.25 and abs(c.x - x0) > 0.35 and max(t.y, t.z) > 0.15]
        if not r: continue
        grupos = collections.Counter((round(c.y, 1), "E" if c.x < x0 else "D") for c, t, n in r)
        print(o.name[:32], [m.name for m in o.data.materials][:2], len(r), "ilhas; posições:", dict(grupos.most_common(8)), "maior:", max(round(max(t.y, t.z), 2) for c, t, n in r))
