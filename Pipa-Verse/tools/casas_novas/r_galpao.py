# Galpão: tira a placa de asfalto (Material2.002, 21×24 m) que veio no modelo; recentra o Empty no galpão.
import bpy, json
from mathutils import Vector
raiz = bpy.data.objects["CASA_Galpao"]
fora = [o for o in raiz.children_recursive if o.type == 'MESH' and any(s.material and s.material.name.startswith("Asphalt01") for s in o.material_slots)]
print("removido", [o.name for o in fora]); bpy.data.batch_remove(fora); bpy.context.view_layer.update()
ps = [o.matrix_world @ Vector(c) for o in raiz.children_recursive if o.type == 'MESH' for c in o.bound_box]
lo = Vector((min(p.x for p in ps), min(p.y for p in ps), min(p.z for p in ps))); hi = Vector((max(p.x for p in ps), max(p.y for p in ps), max(p.z for p in ps)))
d = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z)) - raiz.location
for o in raiz.children: o.matrix_world.translation -= d
raiz.location += d
bpy.context.view_layer.update()
print("tam", [round(v, 2) for v in hi - lo])
bpy.ops.wm.save_mainfile()
