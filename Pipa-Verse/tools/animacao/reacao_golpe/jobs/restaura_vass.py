import bpy
v = bpy.data.objects["vassoura"]; a = bpy.data.actions.get("vassouraAction.010")
if a: v.animation_data_create(); v.animation_data.action = a
v.hide_set(True); print("vassoura:", v.animation_data.action.name if v.animation_data and v.animation_data.action else None)
