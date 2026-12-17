import bpy, os
alvo = r"D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/Conjuntos_Jotaz.blend"
if os.path.normpath(bpy.data.filepath) != os.path.normpath(alvo):
    bpy.ops.wm.save_mainfile(); bpy.ops.wm.open_mainfile(filepath=alvo)
print('arquivo', bpy.data.filepath)
print('esq', [o.name for o in bpy.data.objects if o.name.startswith('Esq_')])
print('corpos', [(c.name, len(c.objects), [o.get('papel') for o in c.objects][:12]) for c in bpy.data.collections if c.name.startswith('Corpo_')])
print('refs', sorted(o.name for o in bpy.data.objects if 'Ref' in o.name))
print('cols', [c.name for c in bpy.data.collections])
for n in [f'{t}_C{i}' for t in ('Blusa', 'Short') for i in range(1, 6)]:
    o = bpy.data.objects.get(n)
    if not o: print(n, 'NAO EXISTE'); continue
    tri = sum(len(p.vertices) - 2 for p in o.data.polygons)
    print(n, o.users_collection[0].name, 'tri', tri, 'mods', [m.type for m in o.modifiers], 'pai', o.parent and o.parent.name, 'grupos', len(o.vertex_groups), 'mats', [m.name for m in o.data.materials], 'mw_id', o.matrix_world == o.matrix_world.Identity(4), 'uv', [u.name for u in o.data.uv_layers])
