import bpy
print(bpy.data.filepath)
for o in bpy.data.objects: print(o.name, o.type, len(o.data.vertices) if o.type=='MESH' else '', o.hide_get() if o.name in bpy.context.view_layer.objects else 'x')
print([a.name for a in bpy.data.actions])
