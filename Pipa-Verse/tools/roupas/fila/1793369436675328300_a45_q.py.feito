import bpy
for n in ('Ref_babylook_F_0_roupa','Ref_camisa_social_F_0_roupa'):
    o=bpy.data.objects.get(n); print(n, o, o and [c.name for c in o.users_collection], o and o.location[:])
print([c.name for c in bpy.context.scene.collection.children])
print([o.name for o in bpy.context.scene.collection.objects])
