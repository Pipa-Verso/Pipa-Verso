import bpy
n = 0
for o in list(bpy.data.objects):
    if o.name.startswith("Roupa_"):
        bpy.data.objects.remove(o, do_unlink=True); n += 1
bpy.data.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_mainfile()
print("roupas removidas:", n, "| restam Roupa_:", sum(1 for o in bpy.data.objects if o.name.startswith("Roupa_")))
