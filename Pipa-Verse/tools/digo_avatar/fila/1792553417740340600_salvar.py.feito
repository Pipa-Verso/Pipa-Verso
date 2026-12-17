import bpy
for im in bpy.data.images:
    if im.is_dirty and im.filepath_raw: im.save()
bpy.ops.wm.save_mainfile()
print('salvo', bpy.data.filepath)
