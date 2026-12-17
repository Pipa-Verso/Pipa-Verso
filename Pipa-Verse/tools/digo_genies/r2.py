import bpy
Q = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/"
bpy.ops.wm.save_mainfile()
bpy.ops.wm.open_mainfile(filepath=r"D:/Pipa Verse/Pipa-Verse/Roupas/Digo/Roupas_Digo.blend")
# tira o que é da Quebrada Store (as peças continuam no arquivo deles)
for c in [c for c in bpy.data.collections if c.name.startswith('QSC_') or c.name in ('Vitrine_QS', 'QS_M', 'QS')]:
    for o in list(c.objects):
        if o.name != 'Camiseta_basica_base': bpy.data.objects.remove(o)
    if c.name != 'QS': bpy.data.collections.remove(c)
bpy.data.collections['QS'].name = 'Digo_roupas'
sc = bpy.context.scene
with bpy.data.libraries.load(Q + 'Bermudas_QuebradaStore.blend') as (a, b): b.objects = ['Bermuda_elastico_base']
with bpy.data.libraries.load(Q + 'Tenis_QuebradaStore.blend') as (a, b): b.objects = ['Tenis_base']; b.collections = ['Ref_tenis_F']
col = bpy.data.collections['Digo_roupas']
for o in (bpy.data.objects['Bermuda_elastico_base'], bpy.data.objects['Tenis_base']): col.objects.link(o)
sc.collection.children.link(bpy.data.collections['Ref_tenis_F'])
bpy.data.orphans_purge(do_recursive=True)
bpy.ops.wm.save_mainfile()
print([c.name for c in bpy.data.collections]); print(sorted(o.name for o in col.objects))
