import bpy, bmesh, numpy as np
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette")
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
o = bpy.data.objects["PecasInternas_PainelEacessorios_0"]; M = o.matrix_world
bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); vis = set()
for v in bm.verts:
    if v.index in vis: continue
    pilha = [v]; vis.add(v.index); ps = []
    while pilha:
        a = pilha.pop(); ps.append(tuple(M @ a.co - O))
        for e in a.link_edges:
            b = e.other_vert(a)
            if b.index not in vis: vis.add(b.index); pilha.append(b)
    P = np.array(ps); mn = P.min(axis=0); mx = P.max(axis=0); c = (mn + mx) / 2
    if 0.2 < c[0] < 0.55 and -1.05 < c[1] < -0.8 and 0.25 < c[2] < 0.75:
        print(len(ps), "centro", np.round(c, 3), "min", np.round(mn, 3), "max", np.round(mx, 3))
