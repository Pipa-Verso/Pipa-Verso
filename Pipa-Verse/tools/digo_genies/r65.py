import bpy, shutil
bpy.ops.wm.save_mainfile(); shutil.copy(bpy.data.filepath, bpy.data.filepath.replace('.blend', '_v12_camiseta_limpa_2026-10-30.blend'))
for c in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(c.name)
    if lc: lc.hide_viewport = c.name not in ('Digo_genies', 'Digo_cabeca', 'Digo_roupas', 'Esqueleto_Esq_Digo_genies')
print('salvo')
