import bpy
print(sorted(a.name for a in bpy.data.actions if "escada_mao" in a.name or "mao" in a.name.lower()))
print("objs:", [o.name for o in bpy.data.objects][:30])
