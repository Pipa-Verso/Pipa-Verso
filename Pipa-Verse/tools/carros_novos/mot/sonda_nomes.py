import bpy
for o in bpy.data.objects:
    if o.name.startswith(("Chevette_", "Veiculo_", "Onibus_")):
        print(o.name, [c.name for c in o.users_collection], o.parent.name if o.parent else None, tuple(round(x, 3) for x in o.matrix_world.translation))
