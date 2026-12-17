import bpy
print("ok", bpy.data.filepath, [(o.name, o.type, len(o.data.polygons) if o.type=='MESH' else 0) for o in bpy.data.objects])
print("agua z", bpy.data.objects["Lago_agua"].data.vertices[0].co.z, "mats", [m.name for m in bpy.data.materials])
