import bpy
print('ARQ', bpy.data.filepath)
print('COLS', [c.name for c in bpy.data.collections])
print('M', [o.name for o in bpy.data.objects if o.name.endswith('_M') or 'Esq' in o.name or o.name.startswith('Ref_')][:60])
