import bpy
n = 0
for o in list(bpy.data.objects):
    if o.name.startswith('tmp_cab'): bpy.data.objects.remove(o, do_unlink=True); n += 1
for m in list(bpy.data.meshes):
    if m.users == 0: bpy.data.meshes.remove(m)
print('cópias temporárias apagadas:', n)
