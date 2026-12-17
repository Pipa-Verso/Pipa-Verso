import bpy
for c in bpy.data.collections:
    n = len(c.all_objects)
    if "fic" in c.name.lower() or "Ref" in c.name or n < 80: print(c.name, n, [o.name for o in c.objects][:6])
