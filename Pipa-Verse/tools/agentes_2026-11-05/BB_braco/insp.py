import bpy
print(bpy.data.filepath)
print([ (o.name,o.type) for o in bpy.data.objects][:60])
print([a.name for a in bpy.data.actions])
G=bpy.data.objects.get("Genies"); print(G, G.animation_data.action if G and G.animation_data else None)
