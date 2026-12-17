# ajuste: o FBX está em cm com Y para cima → escala 0,022 (= 2,2 × 0,01) e +90° em X (Y→Z). Mede de novo no mundo.
import bpy, math
from mathutils import Vector
R = bpy.data.objects["Skate"]; R.scale = (0.022,) * 3; R.rotation_euler = (math.radians(90), 0, 0); R.location = (0, 0, 0)
bpy.context.view_layer.update()
xs=[];ys=[];zs=[]; rodas=[]; deck=None
for o in R.children_recursive:
    if o.type != 'MESH': continue
    cs = [o.matrix_world @ Vector(c) for c in o.bound_box]
    for w in cs: xs.append(w.x); ys.append(w.y); zs.append(w.z)
    if o.name.startswith("Wheels"): rodas.append((o.name, tuple(round(k, 4) for k in (sum(cs, Vector()) / 8)), round((max(c.z for c in cs) - min(c.z for c in cs)) / 2, 4)))
    if o.name == "Skating_Board": deck = (min(c.x for c in cs), max(c.x for c in cs), min(c.y for c in cs), max(c.y for c in cs), min(c.z for c in cs), max(c.z for c in cs))
print(f"bounds mundo x[{min(xs):.3f},{max(xs):.3f}] y[{min(ys):.3f},{max(ys):.3f}] z[{min(zs):.3f},{max(zs):.3f}]")
print("deck (x0,x1,y0,y1,z0,z1):", tuple(round(v, 4) for v in deck))
print("rodas (centro, raio):", rodas)
# vértices do shape: topo (z máx) por faixa ao longo do eixo longo para achar o concave e os parafusos (x das rodas)
me = bpy.data.objects["Skating_Board"]; dg = bpy.context.evaluated_depsgraph_get(); ev = me.evaluated_get(dg).to_mesh(); M = me.matrix_world
vs = [M @ v.co for v in ev.vertices]; me.evaluated_get(dg).to_mesh_clear()
longo = 'y' if (max(ys)-min(ys)) > (max(xs)-min(xs)) else 'x'
print("eixo longo:", longo, "| nº verts", len(vs))
import collections
faixas = collections.defaultdict(list)
for v in vs: faixas[round(getattr(v, longo), 2)].append(v.z)
for k in sorted(faixas)[::6]: print(f"  {longo}={k:+.2f} topo z={max(faixas[k]):.3f} fundo z={min(faixas[k]):.3f}")
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath); print("salvo")
