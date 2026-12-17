import bpy
if bpy.data.is_dirty: bpy.ops.wm.save_mainfile()
bpy.app.timers.register(lambda: bpy.ops.wm.quit_blender(), first_interval=1.0)
print("fechando", bpy.data.filepath)
