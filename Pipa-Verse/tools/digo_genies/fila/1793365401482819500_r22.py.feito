import bpy, shutil
bpy.data.orphans_purge(do_recursive=True)
print(sorted(im.name for im in bpy.data.images if 'Digo' in im.name and ('Bermuda' in im.name or 'Camiseta' in im.name)))
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace('.blend', '_v8_roupas_2026-10-30.blend'))
for o in bpy.data.objects: 
    if o.name in ('Digo_genies_7_roupa', 'Digo_genies_8_roupa'): print(o.name, o.hide_get())
