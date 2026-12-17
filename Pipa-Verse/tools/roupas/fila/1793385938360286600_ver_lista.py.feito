import bpy
print('ARQ', bpy.data.filepath)
for c in bpy.data.collections:
    if c.name.startswith('A') or c.name.startswith('Corpo'):
        print('COL', c.name, '|', ', '.join(o.name for o in c.objects))
