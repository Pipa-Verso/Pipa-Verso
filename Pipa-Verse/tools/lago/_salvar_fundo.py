import bpy
for m in list(bpy.data.meshes):
    if m.users == 0: bpy.data.meshes.remove(m)
bpy.ops.wm.save_mainfile()
print("salvo", bpy.data.filepath, len(bpy.data.collections["Fundo_lago"].all_objects), "objetos no Fundo_lago")
