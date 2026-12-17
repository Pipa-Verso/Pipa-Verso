import bpy, bmesh
from mathutils import Vector
raiz = bpy.data.objects["Veiculo_Onibus"]; Ri = raiz.matrix_world.inverted()
CV = Vector((-0.68, 5.03, 1.46))
for o in raiz.children_recursive:
    if o.type != "MESH" or o.name.startswith("Onibus_"): continue
    M = Ri @ o.matrix_world
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); vis = set()
    for v in bm.verts:
        if v.index in vis: continue
        s, p = [], [v]; vis.add(v.index)
        while p:
            a = p.pop(); s.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in vis: vis.add(b.index); p.append(b)
        cs = [M @ a.co for a in s]
        lo = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); hi = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
        tam = hi - lo
        if max(tam) < 1.2 and -1.0 < lo.x and hi.x < -0.35 and 4.6 < lo.y and hi.y < 5.8 and lo.z > 0.5 and hi.z < 1.75:
            mats = {o.data.materials[f.material_index].name if o.data.materials else "-" for f in bm.faces if f.verts[0] in set(s)} if len(s) < 3000 else {"?"}
            print(o.name, len(s), "lo", tuple(round(x,3) for x in lo), "hi", tuple(round(x,3) for x in hi), mats)
    bm.free()
for n in ("Onibus_Volante", "Onibus_Alavanca", "Onibus_Coluna_Cambio", "Onibus_Pedal_Acel"):
    o = bpy.data.objects.get(n); print(n, o and tuple(round(x,3) for x in o.location))
