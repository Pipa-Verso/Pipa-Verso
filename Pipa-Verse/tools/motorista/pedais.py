import bpy, bmesh
from mathutils import Vector
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Fusca")
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
col = bpy.data.collections["Mot_" + CARRO]
for o in col.all_objects:
    if o.type != 'MESH' or not o.data.polygons or "_Roda_" in o.name: continue
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); vis = set(); M = o.matrix_world
    for v in bm.verts:
        if v.index in vis: continue
        pilha = [v]; vis.add(v.index); cs = []
        while pilha:
            a = pilha.pop(); cs.append(M @ a.co - O)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in vis: vis.add(b.index); pilha.append(b)
        mn = Vector([min(c[k] for c in cs) for k in range(3)]); mx = Vector([max(c[k] for c in cs) for k in range(3)]); c = (mn + mx) / 2; t = mx - mn
        if -1.15 < c.y < -0.55 and 0.2 < c.z < 0.6 and 0.05 < c.x < 0.7 and max(t) < 0.3 and len(cs) > 8:
            print(o.name[:14], [m.name for m in o.data.materials][:1], "centro", tuple(round(x, 3) for x in c), "tam", tuple(round(x, 3) for x in t), len(cs))
    bm.free()
