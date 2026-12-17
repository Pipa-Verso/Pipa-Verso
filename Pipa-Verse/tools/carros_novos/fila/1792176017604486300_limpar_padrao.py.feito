import bpy
for n in ("Cube", "Light", "Camera"):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
bpy.context.scene.view_settings.view_transform = "AgX"
print([o.name for o in bpy.context.scene.objects])
