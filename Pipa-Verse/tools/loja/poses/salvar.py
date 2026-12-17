import bpy
bpy.context.scene.frame_set(0)
bpy.ops.wm.save_mainfile()
print(bpy.data.filepath)
