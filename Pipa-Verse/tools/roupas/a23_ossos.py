import bpy
a = bpy.data.objects['Esq_F']
print([b.name for b in a.data.bones if b.name.startswith('Left') and 'Hand' not in b.name[8:] or b.name=='LeftHandBind'])
