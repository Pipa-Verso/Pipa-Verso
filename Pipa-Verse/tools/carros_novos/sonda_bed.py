import bpy, bmesh
from mathutils import Vector
raiz = bpy.data.objects["Veiculo_CaminhaoGas"]; inv = raiz.matrix_world.inverted()
o = next(c for c in raiz.children_recursive if "Flatbed_Trim" in c.name)
bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(inv @ o.matrix_world); bm.verts.ensure_lookup_table()
vistos = set(); il = []
for v in bm.verts:
    if v.index in vistos: continue
    s, p = [], [v]; vistos.add(v.index)
    while p:
        a = p.pop(); s.append(a)
        for e in a.link_edges:
            b = e.other_vert(a)
            if b.index not in vistos: vistos.add(b.index); p.append(b)
    cs = [a.co for a in s]
    mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
    il.append((len(s), mn, mx))
il.sort(key=lambda t: -t[0])
for n, mn, mx in il:
    print(f"{n:5d}v x[{mn.x:+.2f},{mx.x:+.2f}] y[{mn.y:+.2f},{mx.y:+.2f}] z[{mn.z:.2f},{mx.z:.2f}]")
print(len(il), "ilhas")
