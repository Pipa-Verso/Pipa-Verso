import bpy
print('OBJ', [o.name for o in bpy.data.objects if o.name.startswith('Ref_tenis') or o.name.startswith('Ref_canvas')])
