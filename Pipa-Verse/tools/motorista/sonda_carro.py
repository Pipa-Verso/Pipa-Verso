# mede o interior de um veículo (lado do motorista = +x deste referencial): volante (ilha em anel), assento, encosto, pedais
import bpy, bmesh, numpy as np
from mathutils import Vector
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette")
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
for c in ("Fusca", "Chevette", "Kia", "Onibus"): bpy.data.collections["Mot_" + c].hide_viewport = (c != CARRO)
col = bpy.data.collections["Mot_" + CARRO]
G.hide_set(True); bpy.data.objects["Default"].hide_set(True)
bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); sc = bpy.context.scene
cs = [o.matrix_world @ Vector(c) - O for o in col.all_objects if o.type == 'MESH' and o.data.polygons and "_Roda_" not in o.name and not o.name.endswith("_LOD1") for c in o.bound_box]
mn = Vector([min(c[k] for c in cs) for k in range(3)]); mx = Vector([max(c[k] for c in cs) for k in range(3)])
print(CARRO, "caixa", tuple(round(x, 2) for x in mn), tuple(round(x, 2) for x in mx))
# volante: ilhas em forma de anel (plano), diâmetro 0,30-0,55 m, na metade da frente, lado do motorista
cand = []
for o in col.all_objects:
    if o.type != 'MESH' or not o.data.polygons or "_Roda_" in o.name or o.name.endswith("_LOD1"): continue
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); vis = set(); M = o.matrix_world
    for v in bm.verts:
        if v.index in vis: continue
        pilha = [v]; vis.add(v.index); ps = []
        while pilha:
            a = pilha.pop(); ps.append(M @ a.co - O)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in vis: vis.add(b.index); pilha.append(b)
        if len(ps) < 40: continue
        P = np.array([tuple(p) for p in ps]); c = P.mean(axis=0); _, S, Vt = np.linalg.svd(P - c)
        rp = np.linalg.norm((P - c) - np.outer((P - c) @ Vt[2], Vt[2]), axis=1)
        diam = 2 * np.percentile(rp, 99)
        if 0.28 < diam < 0.6 and S[2] / max(S[0], 1e-6) < 0.25 and c[1] < 0 and c[0] > 0.05 and np.percentile(rp, 10) > 0.35 * diam / 2:
            cand.append((o.name, tuple(round(x, 3) for x in c), round(float(diam), 3), len(ps)))
    bm.free()
print("volante candidatos:", cand)
X = mn.x + (mx.x - mn.x) * 0.72                                        # linha do banco do motorista
X = float(bpy.app.driver_namespace.get("x_banco", X))
print("x do banco do motorista %.2f" % X)
def desce(x, y):
    o = O + Vector((x, y, mx.z + 0.5)); hs = []
    for _ in range(4):
        ok, loc, n, i, ob, mw = sc.ray_cast(dg, o, Vector((0, 0, -1)))
        if not ok: break
        hs.append(f"{ob.name[:10]}@{(loc - O).z:.2f}"); o = loc - Vector((0, 0, 0.005))
    return hs
for k in range(int(mn.y * 20), int(mx.y * 20 * 0.4)):
    y = k / 20; print(f"  y={y:+.2f}", desce(X, y))
for z in (0.45, 0.55, 0.65, 0.75, 0.85, 0.95, 1.05):
    ok, loc, n, i, ob, mw = sc.ray_cast(dg, O + Vector((X, mn.y + 1.6, z)), Vector((0, 1, 0)))
    print(f"  encosto z={z:.2f}", ob.name[:12] if ok else None, round((loc - O).y, 3) if ok else None)
G.hide_set(False); bpy.data.objects["Default"].hide_set(False)
