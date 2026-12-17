import bpy
LIGAR = globals().get("LIGAR", [])
for o in bpy.data.objects:
    if o.name.startswith("Vila_") and o.instance_collection: o.hide_viewport = not any(o.name == "Vila_" + n for n in LIGAR)
print("ligadas:", [o.name for o in bpy.data.objects if o.name.startswith("Vila_") and not o.hide_viewport])
