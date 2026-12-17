import bpy, collections
bpy.context.preferences.filepaths.file_preview_type = 'NONE'
c = collections.Counter(); ex = collections.defaultdict(list)
for o in bpy.data.objects:
    for m in o.modifiers:
        c[m.type] += 1
        if len(ex[m.type]) < 6: ex[m.type].append(o.name)
print("modificadores:", dict(c)); print({k: v for k, v in ex.items()})
print("cena frame", bpy.context.scene.frame_current, "rigidbody", bpy.context.scene.rigidbody_world is not None)
print("drivers/anim:", sum(1 for o in bpy.data.objects if o.animation_data))
print("objetos", len(bpy.data.objects), "malhas", len(bpy.data.meshes), "imagens", len(bpy.data.images), "pacotes", sum(1 for i in bpy.data.images if i.packed_file))
