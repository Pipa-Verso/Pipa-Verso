import bpy
for o in [o for o in bpy.data.objects if o.name.startswith(("Salao_Quadro_Cortes", "Salao_Quadro_Cabeca"))]: bpy.data.objects.remove(o, do_unlink=True)
print("ok")
