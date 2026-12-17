import bpy, shutil, numpy as np
o = bpy.data.objects['Camiseta_Digo_M']
np.save(r"D:/Pipa Verse/Pipa-Verse/Roupas/Digo/Camiseta_Digo_M_base_digo.npy", np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Base'].data]))
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace('.blend', '_v10_axila_cordoes_2026-10-30.blend'))
for c in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(c.name)
    if lc: lc.hide_viewport = c.name not in ('Digo_genies', 'Digo_cabeca', 'Digo_roupas', 'Esqueleto_Esq_Digo_genies')
print('salvo')
b = bpy.data.objects['Bermuda_Digo_M']
np.save(r"D:/Pipa Verse/Pipa-Verse/Roupas/Digo/Bermuda_Digo_M_base_digo.npy", np.array([v.co[:] for v in b.data.shape_keys.key_blocks['Base'].data]))
