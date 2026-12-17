import bpy
for n in ('xl_remar', 'xl_remar_skate'):
    a = bpy.data.actions[n]; c = a.copy(); c.name = n.replace('xl_remar', 'xl_remar_APROVADA'); c.use_fake_user = True
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath.replace('.blend', '_remar_aprovada_2026-10-15.blend'), copy=True)
print("aprovada salva", sorted(a.name for a in bpy.data.actions if 'remar' in a.name))
