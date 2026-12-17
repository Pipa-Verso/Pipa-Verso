import bpy
print("arquivo", bpy.data.filepath, "sujo", bpy.data.is_dirty)
for a in sorted(bpy.data.actions, key=lambda a: a.name):
    if "chuva" in a.name or "guarda" in a.name:
        print("ACAO", a.name, tuple(a.frame_range), "fake", a.use_fake_user, "users", a.users)
for o in bpy.data.objects:
    if o.type in ("ARMATURE",) or "Guarda" in o.name or "Genies" in o.name:
        print("OBJ", o.name, o.type, "pai", o.parent.name if o.parent else None, "acao", o.animation_data.action.name if o.animation_data and o.animation_data.action else None, "escala", tuple(round(s,4) for s in o.scale), "mats", [m.name for m in getattr(o.data,'materials',[]) if m])
