import bpy
for c in bpy.data.collections:
    print(c.name, [(o.name, o.type, o.hide_viewport, o.hide_get()) for o in c.objects])
