import bpy, bmesh
from mathutils import Vector
raiz = bpy.data.objects["Veiculo_Chevette"]; Ri = raiz.matrix_world.inverted()
for o in raiz.children_recursive:
    if o.type != "MESH" or "interior" not in o.name.lower(): continue
    bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(Ri @ o.matrix_world); bm.verts.ensure_lookup_table(); vis = set()
    for v in bm.verts:
        if v.index in vis: continue
        s, p = [], [v]; vis.add(v.index)
        while p:
            a = p.pop(); s.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in vis: vis.add(b.index); p.append(b)
        cs = [a.co for a in s]
        mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
        # perto do ponto (-0.369, 0.873, 0.441) no referencial do carro
        alvo = Vector((-0.369, 0.873, 0.441))
        if all(mn[i] - 0.04 < alvo[i] < mx[i] + 0.04 for i in range(3)):
            print(o.name[:30], "ilha", len(s), "v  caixa", tuple(round(x, 3) for x in mn), tuple(round(x, 3) for x in mx))
    bm.free()
