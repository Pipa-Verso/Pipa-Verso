import bpy
oa = bpy.data.objects.get("Lago_agua")
print("arquivo", bpy.data.filepath)
print("água:", len(oa.data.vertices), "vértices; modificadores:", [m.type for m in oa.modifiers])
print("coleção de teste:", "Lago_teste_fisica" in bpy.data.collections)
dp = [o.name for o in bpy.data.objects if any(m.type == 'DYNAMIC_PAINT' for m in o.modifiers)]
print("objetos com Dynamic Paint:", dp)
print("objetos:", len(bpy.data.objects))
