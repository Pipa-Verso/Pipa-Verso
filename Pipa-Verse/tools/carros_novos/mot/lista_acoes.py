import bpy
print(sorted(a.name for a in bpy.data.actions if "chevette" in a.name.lower() or "onibus" in a.name.lower()))
