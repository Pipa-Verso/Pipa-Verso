import bpy
for n in ("varrer", "varrer_ida", "varrer_volta", "varrer_mureta", "andar_vassoura", "vassouraAction.010"):
    a = bpy.data.actions.get(n)
    if a: print(n, tuple(a.frame_range), "usuarios", a.users, "fake", a.use_fake_user, [s.identifier for s in getattr(a, "slots", [])][:3])
print([o.name for o in bpy.data.objects if "vass" in o.name.lower()])
