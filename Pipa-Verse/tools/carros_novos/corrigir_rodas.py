import bpy, json, os
from mathutils import Matrix, Vector
rj = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\rodas_novos.json"))
out = []
for raiz in [o for o in bpy.data.objects if o.name.startswith("Veiculo_")]:
    nome = raiz.name[8:]
    for k in ("DE", "DD"):
        r = bpy.data.objects[f"{nome}_Roda_{k}"]; pv = bpy.data.objects[f"{nome}_Pivo_{k}"]
        r.matrix_parent_inverse = Matrix.Identity(4); r.location = (0, 0, 0); r.rotation_euler = (0, 0, 0)
    bpy.context.view_layer.update()
    for k in ("DE", "DD", "TE", "TD"):
        r = bpy.data.objects[f"{nome}_Roda_{k}"]
        local = raiz.matrix_world.inverted() @ r.matrix_world.translation
        esp = Vector(rj[nome]["Roda_" + k]["centro"])
        out.append(f"{nome} {k} erro {(local - esp).length*100:.1f} cm")
print("\n".join(o for o in out if not o.endswith(" 0.0 cm")) or "todas as rodas no lugar (erro 0)")
bpy.ops.wm.save_mainfile()
