import bpy
antes = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=r"D:/Pipa Verse/Pipa-Verse/Objetos dos npcs/celular.glb")
novos = [o for o in bpy.data.objects if o not in antes]
for o in novos:
    print(o.name, o.type, tuple(round(x, 3) for x in o.dimensions), "pai", o.parent.name if o.parent else None)
