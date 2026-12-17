import bpy
print(bpy.data.filepath, "| objetos", len(bpy.data.objects), "| ações v2/P01c:", sorted((a.name, int(a.frame_range[1]) + 1) for a in bpy.data.actions if "_v2" in a.name or a.name.startswith("P01c")))
