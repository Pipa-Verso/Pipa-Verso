import bpy
print(bpy.data.filepath)
for c in bpy.data.collections:
    print(c.name, len(c.objects), [o.name for o in c.objects][:8])
