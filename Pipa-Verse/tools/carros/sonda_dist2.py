import bpy
sc = bpy.context.scene
for v in ("Fusca", "Chevette"):
    r = bpy.data.objects["Veiculo_" + v]
    ad = r.animation_data; print(v, "action", ad.action.name if ad and ad.action else None, "users", ad.action.users if ad and ad.action else None)
    out = []
    for f in (1, 60, 120, 180, 240, 300, 345, 360, 375):
        sc.frame_set(f); out.append((f, tuple(round(c, 1) for c in r.matrix_world.translation), round(r.rotation_euler.z, 2)))
    print(out)
sc.frame_set(1)
