import bpy
for n in ('sk_pegar', 'sk_carregar', 'sk_largar'):
    for suf in ('', '_skate'):
        a = bpy.data.actions[n + suf]; nv = n + '_APROVADA' + suf
        if bpy.data.actions.get(nv): bpy.data.actions.remove(bpy.data.actions[nv])
        c = a.copy(); c.name = nv; c.use_fake_user = True
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath.replace('.blend', '_pegar_aprovado_2026-10-16.blend'), copy=True)
print("aprovadas: sk_pegar, sk_carregar, sk_largar")
