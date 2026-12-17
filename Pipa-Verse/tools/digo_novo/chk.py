import bpy
R = bpy.data.objects["Digo_novo_rig"]
print("visivel", R.visible_get(), "hide", R.hide_get(), "hide_vp", R.hide_viewport, "cols", [c.name for c in R.users_collection])
print("bonecols", [(c.name, c.is_visible) for c in R.data.collections_all])
print("ossos ocultos", sum(b.hide for b in R.data.bones))
w=[a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type=='VIEW_3D'][0].spaces.active
print("overlay ossos", w.overlay.show_bones, "vis tipos", w.show_object_viewport_armature)
