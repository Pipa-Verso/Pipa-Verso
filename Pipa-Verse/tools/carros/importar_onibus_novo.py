# Ônibus novo (06/10/2026, Eduardo): Busscar Ecoss MB OF-1721 (Sketchfab, QCY, CC-BY-4.0) no lugar do Caio Apache.
# Importa numa coleção própria "Onibus_novo" (x = 40, ao lado) e lista cada malha em coordenadas de mundo.
import bpy, os
from mathutils import Vector, Matrix
ARQ = r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Carros\Onibus novo.glb"
if "Onibus_novo" in bpy.data.collections:
    c = bpy.data.collections["Onibus_novo"]; bpy.data.batch_remove(ids=list(c.all_objects)); bpy.data.collections.remove(c)
antes = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=ARQ)
novos = [o for o in bpy.data.objects if o not in antes]
col = bpy.data.collections.new("Onibus_novo"); bpy.context.scene.collection.children.link(col)
for o in novos:
    for c in list(o.users_collection): c.objects.unlink(o)
    col.objects.link(o)
vl = bpy.context.view_layer; vl.update()
mw = {o.name: o.matrix_world.copy() for o in novos}
for o in novos:
    if o.type == 'MESH' and o.data.users > 1: o.data = o.data.copy()
for o in novos: o.parent = None
for o in novos:
    if o.type == 'MESH': o.matrix_world = Matrix.Identity(4); o.data.transform(mw[o.name])
bpy.data.batch_remove(ids=[o for o in novos if o.type != 'MESH'])
vl.update()
ms = list(col.objects)
for o in sorted(ms, key=lambda o: o.name):
    cs = [v.co for v in o.data.vertices]
    if not cs: continue
    a = Vector([min(c[k] for c in cs) for k in range(3)]); b = Vector([max(c[k] for c in cs) for k in range(3)])
    print(f"{o.name[:30]:30s} {len(o.data.polygons):6d} c {tuple(round(v, 2) for v in (a + b) / 2)} t {tuple(round(v, 2) for v in b - a)}")
