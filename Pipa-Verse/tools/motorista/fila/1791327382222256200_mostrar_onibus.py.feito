import bpy
for o in bpy.data.collections["Mot_Onibus"].all_objects: o.hide_set(False)
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == "VIEW_3D"][0]
ar.spaces.active.shading.type = 'MATERIAL'
