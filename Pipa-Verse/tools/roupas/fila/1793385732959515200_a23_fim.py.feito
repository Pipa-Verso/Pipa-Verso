import bpy
for cn in ('A2_Ref_tank', 'A2_Ref_shiny', 'A3_Ref_crop', 'A3_Ref_saia'):
    c = bpy.data.collections.get(cn)
    if c:
        for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(c)
for c in sorted(bpy.data.collections, key=lambda c: c.name):
    if c.name.startswith(('A2_', 'A3_', 'A8_', 'A10_', 'A12_', 'A13_')):
        print(c.name, [(o.name, len(o.data.polygons), o.data.materials[0].name if o.data.materials else '-') for o in c.objects])
bpy.ops.wm.save_mainfile(); print('salvo', bpy.data.filepath)
