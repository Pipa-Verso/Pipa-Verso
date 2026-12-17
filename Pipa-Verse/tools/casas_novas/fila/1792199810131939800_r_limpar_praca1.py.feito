# Casa1 da Praça: tira o chão 30x30 (Plane.003) e o piso solto (Floor.001) que vieram do Sketchfab
# e põe o pé da casa (z da base das paredes) no z=0 do Empty.
import bpy
from mathutils import Vector
raiz = bpy.data.objects["CASA_Praca_Casa1"]
fora = [o for o in raiz.children_recursive if o.name in ("Plane.003", "Floor.001")]
for o in fora: print("removido", o.name, [round(v, 2) for v in o.dimensions])
bpy.data.batch_remove(fora)
bpy.context.view_layer.update()
zs = [(o.matrix_world @ Vector(c)).z for o in raiz.children_recursive if o.type == 'MESH' for c in o.bound_box]
dz = min(zs) - raiz.location.z
for o in raiz.children:
    o.location.z -= dz / raiz.scale.z
bpy.context.view_layer.update()
ps = [o.matrix_world @ Vector(c) for o in raiz.children_recursive if o.type == 'MESH' for c in o.bound_box]
print("base subiu", round(dz, 3), "tam", [round(max(p[i] for p in ps) - min(p[i] for p in ps), 2) for i in range(3)])
bpy.ops.wm.save_mainfile()
