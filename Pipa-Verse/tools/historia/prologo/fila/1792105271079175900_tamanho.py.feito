import bpy
ms = sorted(bpy.data.meshes, key=lambda m: -len(m.vertices))
print("malhas", len(bpy.data.meshes), "órfãs", sum(1 for m in bpy.data.meshes if m.users == 0), "vértices total", sum(len(m.vertices) for m in bpy.data.meshes))
for m in ms[:12]: print("  ", m.name, len(m.vertices), "usos", m.users, "fake", m.use_fake_user)
print("imagens", len(bpy.data.images), [ (i.name, i.packed_file is not None) for i in bpy.data.images if i.packed_file][:10])
print("objetos", len(bpy.data.objects), "materiais", len(bpy.data.materials), "texturas", len(bpy.data.textures))
