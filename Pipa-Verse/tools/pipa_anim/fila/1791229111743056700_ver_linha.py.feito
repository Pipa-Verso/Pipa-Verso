import bpy
for o in bpy.data.objects:
    if "linha" in o.name.lower() or "carretel" in o.name.lower():
        ad = o.animation_data
        print(o.name, o.type, o.hide_viewport, o.hide_get(), ad.action.name if ad and ad.action else None)
print([a.name for a in bpy.data.actions if "linha" in a.name])
