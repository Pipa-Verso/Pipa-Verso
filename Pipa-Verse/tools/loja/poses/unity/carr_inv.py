import bpy
print(bpy.data.filepath)
G = bpy.data.objects["Genies"]; print("acao", G.animation_data.action.name if G.animation_data.action else None)
for o in bpy.data.objects:
    if o.animation_data and o.animation_data.action and o.name != "Genies" or "arretel" in o.name:
        print(o.name, o.type, o.parent.name if o.parent else "", o.animation_data.action.name if o.animation_data and o.animation_data.action else "", o.visible_get(), [c.name for c in o.children][:8])
