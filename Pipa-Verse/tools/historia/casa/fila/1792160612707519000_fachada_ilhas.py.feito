import bpy, bmesh
from mathutils import Vector
for n in ("Casa_G131_Pedras", "Casa_G131_Marcas"):
    o = bpy.data.objects[n]; mw = o.matrix_world; bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table()
    visto = set()
    for f in bm.faces:
        if f.index in visto: continue
        pilha, ilha = [f], []
        while pilha:
            g = pilha.pop()
            if g.index in visto: continue
            visto.add(g.index); ilha.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in visto: pilha.append(h)
        vs = [mw @ v.co for g in ilha for v in g.verts]
        mn = [min(p[i] for p in vs) for i in range(3)]; mx = [max(p[i] for p in vs) for i in range(3)]
        if mx[0] > -40.95 and mn[0] < -38.55 and mx[1] > 54.3 and mn[2] < 2.1:
            print(n, "ilha", [round(v, 2) for v in mn], [round(v, 2) for v in mx], len(ilha))
    bm.free()
