import bpy
for o in list(bpy.data.objects):
    if o.name.startswith("corte_"): bpy.data.objects.remove(o)
for o in bpy.data.objects:
    for m in list(o.modifiers):
        if m.name == "corte_foto": o.modifiers.remove(m)
print("limpo")
