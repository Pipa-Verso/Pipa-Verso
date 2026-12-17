import bpy
print(bpy.data.filepath)
print("objetos:", len(bpy.data.objects), "acoes:", len(bpy.data.actions))
print([o.name for o in bpy.data.objects if o.type=='ARMATURE'])
print(sorted(a.name for a in bpy.data.actions if 'APROVADA' in a.name or a.name.startswith('digo')))
print("colecoes:", [c.name for c in bpy.data.collections])
