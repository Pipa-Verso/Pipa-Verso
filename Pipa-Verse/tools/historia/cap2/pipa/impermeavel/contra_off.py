import bpy
for n in ("Sol", "Preenche"): bpy.data.objects[n].hide_viewport = False
bpy.data.objects["Luz_contra"].data.energy = 900
