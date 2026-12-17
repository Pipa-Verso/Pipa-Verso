import bpy
for o in bpy.data.objects:
    if o.type != 'MESH': continue
    arm = [m.object.name for m in o.modifiers if m.type == 'ARMATURE' and m.object]
    if arm or o.name.startswith(('Ref_', 'Camisa', 'Calca', 'Bone')):
        print('M', o.name, [c.name for c in o.users_collection], arm, len(o.vertex_groups), len(o.data.vertices), o.parent.name if o.parent else None)
for o in bpy.data.objects:
    if o.type == 'ARMATURE': print('A', o.name, [c.name for c in o.users_collection], len(o.data.bones), tuple(round(x,3) for x in o.location))
