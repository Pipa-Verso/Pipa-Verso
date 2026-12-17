import bpy
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
for n in ("Fusca", "Chevette", "Kia", "Onibus"):
    r = bpy.data.objects["Veiculo_" + n]; r.location = O
bpy.context.view_layer.update(); print("carros na origem do avatar", tuple(O))
