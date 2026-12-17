import bpy
col = bpy.data.collections.get("Oficina_Quintal")
n = 0
if col:
    for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True); n += 1
print("removidos", n)
