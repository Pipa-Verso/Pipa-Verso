import bpy
for c in ("Fusca", "Chevette", "Kia", "Onibus"):
    vaz = [(o.name, o.data.name) for o in bpy.data.collections[c].all_objects if o.type == 'MESH' and len(o.data.polygons) == 0]
    print(c, "objetos sem faces:", vaz)
    print("   com faces:", [(o.name[:22], len(o.data.polygons)) for o in bpy.data.collections[c].all_objects if o.type == 'MESH' and len(o.data.polygons) > 0][:30])
