import bpy
bpy.ops.wm.save_mainfile()
p = bpy.data.filepath; f = open(p, "rb"); f.seek(-32, 2); print(p, f.read(4)); f.close()
print([a.name for a in bpy.data.actions if a.name.startswith("andar_")])
