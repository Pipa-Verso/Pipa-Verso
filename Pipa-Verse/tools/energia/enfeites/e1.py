import bpy, os
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Rede Eletrica\Enfeites_Fios.blend")
bpy.ops.import_scene.gltf(filepath=r"D:\Pipa Verse\Pipa-Verse\cenarios\Tenis do poste\worn-out_shoes.glb")
for o in bpy.context.scene.objects:
    if o.type == 'MESH':
        import mathutils
        cs = [o.matrix_world @ mathutils.Vector(c) for c in o.bound_box]
        print(o.name, o.parent.name if o.parent else "-", "min", [round(min(c[i] for c in cs), 3) for i in range(3)], "max", [round(max(c[i] for c in cs), 3) for i in range(3)], len(o.data.polygons), "faces", [m.name for m in o.data.materials])
