import bpy
for a in ("jg_encarar.001", "jg_parado_a_APROVADA.001"):
    x = bpy.data.actions.get(a); print(a, "usuarios", x.users, "fake", x.use_fake_user)
print("objetos fora de cena:", [o.name for o in bpy.data.objects if not o.users_scene])
print("armaduras:", [(a.name, a.users) for a in bpy.data.armatures])
print("malhas sem uso:", [m.name for m in bpy.data.meshes if m.users == 0])
