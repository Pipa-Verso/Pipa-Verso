import bpy
print("sujo", bpy.data.is_dirty, bpy.data.filepath)
if bpy.data.is_dirty:
    for m in list(bpy.data.meshes):
        if m.users == 0: bpy.data.meshes.remove(m)
    bpy.ops.wm.save_mainfile()
bpy.app.timers.register(lambda: bpy.ops.wm.quit_blender(), first_interval=1.0)
print("fechando")
