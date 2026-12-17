import bpy
for c in bpy.data.collections:
    if not c.name.startswith(('A2', 'A3', 'A8', 'A10', 'A12', 'A13')) or c.name.endswith('_M'): continue
    for o in c.objects:
        if o.type != 'MESH': continue
        tri = sum(len(p.vertices) - 2 for p in o.data.polygons)
        print(c.name, '|', o.name, tri, 'z', round(min(v.co.z for v in o.data.vertices), 3), round(max(v.co.z for v in o.data.vertices), 3),
              'grupos', len(o.vertex_groups), 'pai', o.parent.name if o.parent else '-', 'mw_id', o.matrix_world == o.matrix_world.Identity(4))
print([c.name for c in bpy.data.collections if 'Ref' in c.name or 'saia' in c.name.lower() or 'dress' in c.name.lower()])
