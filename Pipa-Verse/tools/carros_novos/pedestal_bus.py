import bpy, bmesh
from mathutils import Vector, Matrix
raiz = bpy.data.objects["Veiculo_Onibus"]; col = raiz.users_collection[0]
al = bpy.data.objects["Onibus_Alavanca"]; topo = al.location.copy()
piso = 0.6303
if bpy.data.objects.get("Onibus_Coluna_Cambio"): bpy.data.objects.remove(bpy.data.objects["Onibus_Coluna_Cambio"], do_unlink=True)
bm = bmesh.new(); r = bmesh.ops.create_cube(bm, size=1.0)
h = topo.z - piso
for v in r["verts"]: v.co = Vector((v.co.x * 0.12, v.co.y * 0.14, v.co.z * h)) + Vector((0, 0, -h / 2))
me = bpy.data.meshes.new("Onibus_Coluna_Cambio"); bm.to_mesh(me); bm.free()
me.materials.append(bpy.data.materials.get("black"))
ob = bpy.data.objects.new("Onibus_Coluna_Cambio", me); col.objects.link(ob); ob.parent = raiz; ob.matrix_parent_inverse = Matrix.Identity(4); ob.location = topo
al.hide_set(False)
print("coluna", round(h, 3), "m")
bpy.ops.wm.save_mainfile()
