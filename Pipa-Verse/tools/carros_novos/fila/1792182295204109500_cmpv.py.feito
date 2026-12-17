import bpy
r=bpy.data.objects["Veiculo_Chevette"]; v=bpy.data.objects["Chevette_Volante"]
print("carros_novos:", tuple(round(x,3) for x in r.matrix_world.inverted() @ v.matrix_world.translation))
