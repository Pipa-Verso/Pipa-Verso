import bpy,json
print('ACTIONS',[(a.name, list(a.frame_range)) for a in bpy.data.actions])
a=bpy.data.objects.get('Genies')
print('ARMATURE',a.name if a else None, str(a.matrix_world) if a else '')
