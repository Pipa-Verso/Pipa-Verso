import bpy
bpy.context.scene.frame_set(1)
bpy.app.driver_namespace["carro_motorista"] = "Onibus"
# Banco do motorista do ônibus novo (06/10/2026): separado da malha poltrona_0 num objeto próprio e regulado para a frente
# no trilho (+0,10 m em Y local), como o motorista faz no ônibus real — a perna do avatar não alcançava o acelerador com o
# banco todo para trás (pé pendurado no ar, tornozelo 48°). Vale para motorista_genies.blend (Mot_Onibus) e
# carros_animados.blend (Onibus): as duas cópias do ônibus precisam ficar iguais para o Unity.
import bpy, bmesh
from mathutils import Vector, Matrix
AVANCO = 0.10
col = bpy.data.collections.get("Mot_Onibus") or bpy.data.collections["Onibus"]
raiz = next(o for o in col.objects if o.name.startswith("Veiculo_"))
if bpy.data.objects.get("Onibus_Banco_Motorista"): print("banco já separado"); pass
o = next(x for x in col.objects if x.name.startswith("poltrona_0")); M = o.matrix_world; Rinv = raiz.matrix_world.inverted()
bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); uv = bm.loops.layers.uv.active
novo = bmesh.new(); uvn = novo.loops.layers.uv.verify(); vis = set(); apagar = []; mats = []; n_ilhas = 0
for f in bm.faces:
    if f.index in vis: continue
    pilha = [f]; vis.add(f.index); fs = []
    while pilha:
        a = pilha.pop(); fs.append(a)
        for e in a.edges:
            for b in e.link_faces:
                if b.index not in vis: vis.add(b.index); pilha.append(b)
    vs = list({v for f in fs for v in f.verts}); ps = [Rinv @ (M @ v.co) for v in vs]
    c = Vector([(min(p[k] for p in ps) + max(p[k] for p in ps)) / 2 for k in range(3)])
    if not (-1.05 < c.x < -0.45 and 3.85 < c.y < 4.45): continue
    n_ilhas += 1; mp = {v: novo.verts.new(p + Vector((0, AVANCO, 0))) for v, p in zip(vs, ps)}
    for f in fs:
        m = o.data.materials[f.material_index] if o.data.materials else None
        if m not in mats: mats.append(m)
        try:
            nf = novo.faces.new([mp[v] for v in f.verts]); nf.material_index = mats.index(m); nf.smooth = f.smooth
            if uv is not None:
                for la, lb in zip(f.loops, nf.loops): lb[uvn].uv = la[uv].uv
        except ValueError: pass
    apagar += fs
bmesh.ops.delete(bm, geom=list(set(apagar)), context='FACES'); bm.to_mesh(o.data); o.data.update(); bm.free()
me = bpy.data.meshes.new("Onibus_Banco_Motorista"); novo.to_mesh(me); novo.free()
for m in mats: me.materials.append(m)
ob = bpy.data.objects.new("Onibus_Banco_Motorista", me); col.objects.link(ob); ob.parent = raiz; ob.matrix_parent_inverse = Matrix.Identity(4)
print("banco do motorista:", n_ilhas, "peças,", len(me.polygons), "faces, avançado %.2f m" % AVANCO)
