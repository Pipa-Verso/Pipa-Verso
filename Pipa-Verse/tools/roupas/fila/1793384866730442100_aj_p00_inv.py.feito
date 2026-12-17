import bpy
for c in bpy.data.collections:
    if not c.name[:2] in ('A1', 'A4', 'A5', 'A6', 'A7', 'A9', 'A1') and not c.name.startswith(('A11', 'A14', 'A15', 'Ref', 'Corpo', 'Esq')): continue
    for o in c.objects:
        if o.type != 'MESH': print(c.name, o.name, o.type); continue
        me = o.data; tri = sum(len(p.vertices) - 2 for p in me.polygons)
        print(c.name, '|', o.name, '| tri', tri, '| grupos', len(o.vertex_groups), '| pai', o.parent.name if o.parent else '-',
              '| mods', [m.type for m in o.modifiers], '| uv', [u.name for u in me.uv_layers], '| mat', [m.name for m in me.materials][:2])
print([o.name for o in bpy.data.objects if o.name.startswith('Esq')])
