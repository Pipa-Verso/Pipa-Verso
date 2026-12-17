# lista as ilhas (partes soltas) das malhas candidatas a roda de um veículo: centro e tamanho
import bpy, bmesh, sys
from mathutils import Vector
VEIC = "Fusca"
CAND = ["Object_51", "Object_52", "Object_53"]
for n in CAND:
    o = bpy.data.objects[n]; bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table()
    vis = set(); ilhas = []
    for v in bm.verts:
        if v.index in vis: continue
        pilha = [v]; vis.add(v.index); cs = []
        while pilha:
            a = pilha.pop(); cs.append(o.matrix_world @ a.co)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in vis: vis.add(b.index); pilha.append(b)
        mn = Vector([min(c[k] for c in cs) for k in range(3)]); mx = Vector([max(c[k] for c in cs) for k in range(3)])
        ilhas.append(((mn + mx) / 2, mx - mn, len(cs)))
    print(n, len(ilhas), "ilhas")
    for c, t, nv in sorted(ilhas, key=lambda x: (x[0].y, x[0].x))[:16]:
        print("   centro", tuple(round(v, 2) for v in c), "tam", tuple(round(v, 2) for v in t), "verts", nv)
