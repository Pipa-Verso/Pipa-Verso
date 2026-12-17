import bpy
ob = bpy.data.objects; cena = bpy.context.scene
base = [o for o in bpy.data.collections['Digo_genies'].objects if not o.hide_get() and not o.hide_viewport] + [ob['Digo_cabeca'], ob['Tenis_Digo_M'], ob['Meia_Digo_M']]
for n in (1, 2, 3):
    nome = f'Ver_conj{n}'
    c = bpy.data.collections.get(nome) or bpy.data.collections.new(nome)
    for o in base + list(bpy.data.collections[f'Digo_conj{n}'].objects):
        if o.name not in c.objects: c.objects.link(o)
    e = ob.get(nome) or ob.new(nome, None)
    if e.name not in cena.collection.objects: cena.collection.objects.link(e)
    e.instance_type = 'COLLECTION'; e.instance_collection = c; e.location = (0.9 * n, 0, 0)
for a in bpy.context.screen.areas:
    if a.type == 'VIEW_3D':
        s = a.spaces[0]; s.shading.type = 'MATERIAL'
        r = s.region_3d; r.view_location = (1.35, 0, 0.9); r.view_distance = 4.2
        import mathutils; r.view_rotation = mathutils.Euler((1.45, 0, 0)).to_quaternion()
print('ok')
