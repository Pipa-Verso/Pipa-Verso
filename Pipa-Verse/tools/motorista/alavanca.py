# ilhas candidatas a alavanca de câmbio (fina, vertical, no console entre os bancos) e às hastes dos pedais
import bpy, bmesh, numpy as np
from mathutils import Vector
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette")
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
        P = np.array(ps); mn = P.min(axis=0); mx = P.max(axis=0); c = (mn + mx) / 2; t = mx - mn
        # alavanca: no console (|x| < 0.2 em volta do meio do carro), à frente do banco, alta e fina
        if abs(c[0]) < 0.2 and -0.75 < c[1] < -0.15 and 0.3 < c[2] < 0.9 and len(ps) >= 8 and max(t) < 0.45:
            print("CONSOLE", o.name[:16], [m.name for m in o.data.materials][:1], "centro", np.round(c, 3), "tam", np.round(t, 3), len(ps))
        # hastes dos pedais: no pé do motorista, altas e finas
        if 0.15 < c[0] < 0.6 and -1.0 < c[1] < -0.7 and 0.3 < c[2] < 0.7 and t[2] > 0.1 and max(t[0], t[1]) < 0.12:
            print("HASTE", o.name[:16], "centro", np.round(c, 3), "tam", np.round(t, 3), len(ps))
    bm.free()
