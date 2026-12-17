import bpy
print("sujo", bpy.data.is_dirty)
if not bpy.data.is_dirty:
    bpy.app.timers.register(lambda: bpy.ops.wm.quit_blender(), first_interval=1.0)
