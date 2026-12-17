import bpy
for o in bpy.data.objects:
    if o.type in ('CAMERA', 'LIGHT'): o.hide_set(True)
bpy.ops.wm.save_mainfile()
