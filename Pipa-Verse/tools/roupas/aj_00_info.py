import bpy
print(bpy.data.filepath)
for c in bpy.data.collections: print('COL', c.name, len(c.objects), [o.name for o in c.objects][:6])
print([o.name for o in bpy.data.objects if 'guide' in o.name or o.name.startswith('Ref')])
