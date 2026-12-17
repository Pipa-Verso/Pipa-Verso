import bpy
bpy.app.timers.register(lambda: bpy.ops.wm.quit_blender(), first_interval=1.0)
print("saindo")
