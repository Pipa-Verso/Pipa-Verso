import bpy, bmesh, numpy as np
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Fusca")
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
col = bpy.data.collections["Mot_" + CARRO]
for o in col.all_objects:
    if o.type != 'MESH' or not o.data.polygons or "_Roda_" in o.name or o.name.endswith("_LOD1") or o.name.startswith(CARRO + "_"): continue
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
        if 0.0 < c[0] < 0.5 and -1.0 < c[1] < -0.7 and 0.2 < c[2] < 0.55 and max(mx - mn) < 0.3:
            print(o.name[:12], len(ps), "centro", np.round(c, 3), "min", np.round(mn, 3), "max", np.round(mx, 3))
        if abs(c[0]) < 0.2 and -0.8 < c[1] < -0.1 and 0.3 < c[2] < 0.95 and len(ps) >= 8 and max(mx - mn) < 0.45 and (mx - mn)[2] > 0.03:
            print("  CONSOLE", o.name[:12], len(ps), "centro", np.round(c, 3), "tam", np.round(mx - mn, 3))
    bm.free()
