import bpy
col = bpy.data.collections["Jaguar"]
for o in col.all_objects: print(o.name, o.type, "pai", o.parent.name if o.parent else None, "esc", tuple(round(x,3) for x in o.scale), "mods", [m.type + ":" + (getattr(m, 'object', None).name if getattr(m, 'object', None) else "") for m in o.modifiers], "visivel", o.visible_get())
arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
print("ossos", len(arm.data.bones), "deform", sum(b.use_deform for b in arm.data.bones))
for o in col.all_objects:
    if o.type == 'MESH': print(o.name, [m.name for m in o.data.materials])
