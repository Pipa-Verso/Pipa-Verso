import bpy
o = bpy.data.objects.get('D_sobrancelha')
if o: bpy.data.objects.remove(o, do_unlink=True)
print('apagado')
