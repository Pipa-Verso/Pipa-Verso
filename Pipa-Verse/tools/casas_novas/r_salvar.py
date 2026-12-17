import bpy
bpy.context.preferences.filepaths.file_preview_type = 'NONE' if hasattr(bpy.context.preferences.filepaths, "file_preview_type") else None
bpy.ops.wm.save_mainfile()
print(bpy.data.filepath)
