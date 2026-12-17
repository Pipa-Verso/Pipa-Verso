import bpy, os
n = 0
for im in bpy.data.images:
    b = os.path.basename(bpy.path.abspath(im.filepath))
    if b.split('_')[0] in ('A1', 'A6', 'A11') and b.endswith('.png'): im.reload(); n += 1
print('recarregadas', n)
bpy.ops.wm.save_mainfile()
