import bpy
for n in ("filmar_doB","filmar_celular_doB"):
    a=bpy.data.actions.get(n)
    if a: bpy.data.actions.remove(a)
c=bpy.data.objects["Celular_filmar"]; a=bpy.data.actions["filmar_celular"]
c.animation_data.action=a; c.animation_data.action_slot=a.slots[0]
bpy.ops.wm.save_mainfile(); print("salvo")
