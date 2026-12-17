import bpy
bpy.ops.wm.save_mainfile(); print('SALVO', bpy.data.filepath)
bpy.app.timers.register(lambda: bpy.ops.wm.quit_blender(), first_interval=1.0)
