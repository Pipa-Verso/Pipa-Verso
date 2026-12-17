import bpy, bmesh, numpy as np
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Fusca")
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
col = bpy.data.collections["Mot_" + CARRO]
for o in col.all_objects:
    if o.type != 'MESH' or not o.data.polygons or "_Roda_" in o.name or o.name.endswith("_LOD1"): continue
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); vis = set(); M = o.matrix_world
    for v in bm.verts:
        if v.index in vis: continue
        pilha = [v]; vis.add(v.index); ps = []
        while pilha:
            a = pilha.pop(); ps.append(tuple(M @ a.co - O))
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in vis: vis.add(b.index); pilha.append(b)
        P = np.array(ps); mn = P.min(axis=0); mx = P.max(axis=0); c = (mn + mx) / 2
        if abs(c[0]) < 0.06 and -0.7 < c[1] < -0.45 and 0.42 < c[2] < 0.8:
            print(o.name[:12], [m.name for m in o.data.materials][:1], len(ps), "centro", np.round(c, 3), "min", np.round(mn, 3), "max", np.round(mx, 3))
    bm.free()
