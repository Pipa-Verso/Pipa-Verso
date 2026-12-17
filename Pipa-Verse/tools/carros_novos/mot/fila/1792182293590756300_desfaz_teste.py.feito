import bpy
v = bpy.data.objects["Chevette_Volante"]
if "loc0" in v: v.location = v["loc0"]; del v["loc0"]
bpy.context.view_layer.update()
r = bpy.data.objects["Veiculo_Chevette"]
print("volante (referencial da raiz):", tuple(round(x, 3) for x in r.matrix_world.inverted() @ v.matrix_world.translation))
bpy.ops.wm.save_mainfile()
