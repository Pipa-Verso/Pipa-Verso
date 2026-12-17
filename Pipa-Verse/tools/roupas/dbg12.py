import bpy
for c in ('Gari','Corpo_F'):
    print(c, [(o.name, o.type, len(o.data.vertices) if o.type=='MESH' else '', o.hide_viewport) for o in bpy.data.collections[c].objects])
o = bpy.data.objects['Camisa_gari']; print([m.name for m in o.modifiers])
