import bpy
for o in bpy.data.objects:
    if o.parent is None and 'Quarto_Crianca' in [c.name for c in o.users_collection] and o.location.y < 3 and not o.name.startswith('Caderno'):
        print(o.name, o.type, tuple(round(v,2) for v in o.location), tuple(round(v,2) for v in o.dimensions), round(o.rotation_euler.z,2))
