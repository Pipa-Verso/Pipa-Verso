import bpy
bpy.context.scene.frame_set(1); bpy.ops.wm.save_mainfile(); print("salvo", bpy.data.filepath)
