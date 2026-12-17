import bpy
print("sujo:", bpy.data.is_dirty)
def sair():
    bpy.ops.wm.quit_blender(); return None
bpy.app.timers.register(sair, first_interval=1.0)
