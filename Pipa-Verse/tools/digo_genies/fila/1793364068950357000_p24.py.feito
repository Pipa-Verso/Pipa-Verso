import bpy
ob = bpy.data.objects['Digo_cabeca']
print('formas:', [k.name for k in ob.data.shape_keys.key_blocks])
for k in ob.data.shape_keys.key_blocks: k.value = 0.0
for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = c.name in ('Foto', 'Molde')
for o in bpy.context.scene.collection.objects: o.hide_set(True)
bpy.ops.wm.save_mainfile()
import shutil; shutil.copy(bpy.data.filepath, bpy.data.filepath.replace('.blend', '_v7_nariz_suave_2026-10-30.blend'))
