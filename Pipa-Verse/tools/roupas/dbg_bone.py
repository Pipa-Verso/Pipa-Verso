import bpy
r = bpy.data.objects['Ref_bone_F_0_roupa']
w = [g.weight for v in r.data.vertices for g in v.groups]
print('REF', len(w), min(w) if w else None, max(w) if w else None, [m.type for m in r.modifiers])
bpy.context.view_layer.update()
for n in ('Bone_policial_M', 'Bone_gari_M', 'Camisa_policial_M'):
    o = bpy.data.objects[n]; print('POS', n, tuple(round(x,3) for x in o.matrix_world.translation), tuple(o.location), o.parent.name)
