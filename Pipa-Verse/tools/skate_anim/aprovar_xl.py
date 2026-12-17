import bpy
nomes = ['xl_andar', 'xl_remar', 'xl_remar_entra', 'xl_remar_sai', 'xl_curva_esq', 'xl_curva_dir', 'xl_frear', 'xl_ollie_pop', 'xl_ollie_ar']
for n in nomes:
    for suf in ('', '_skate'):
        a = bpy.data.actions[n + suf]; nv = n + '_APROVADA' + suf
        if bpy.data.actions.get(nv): bpy.data.actions.remove(bpy.data.actions[nv])
        c = a.copy(); c.name = nv; c.use_fake_user = True
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath.replace('.blend', '_skaterxl_aprovado_2026-10-15.blend'), copy=True)
print("aprovadas:", len(nomes))
